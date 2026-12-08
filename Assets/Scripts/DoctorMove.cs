using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class DoctorMove : MonoBehaviour
{
    public float speed = 2f;
    public float turnSpeed = 90f;
    CharacterController cc;

    void Start()
    {
        cc = GetComponent<CharacterController>();
        Debug.Log("[DoctorMove] Démarré sur " + gameObject.name);
    }

    void Update()
    {
        var k = Keyboard.current;
        if (k == null) { Debug.LogWarning("[DoctorMove] Pas de clavier détecté"); return; }

        float move = 0f, turn = 0f;
        if (k.upArrowKey.isPressed) move = 1f;
        if (k.downArrowKey.isPressed) move = -1f;
        if (k.rightArrowKey.isPressed) turn = 1f;
        if (k.leftArrowKey.isPressed) turn = -1f;

        if (move != 0 || turn != 0) Debug.Log("[DoctorMove] touche reçue");

        transform.Rotate(0f, turn * turnSpeed * Time.deltaTime, 0f);
        cc.SimpleMove(transform.forward * move * speed);
    }
}