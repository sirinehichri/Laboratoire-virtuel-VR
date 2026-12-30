using UnityEngine;

// Le Doctor devient le corps du joueur : il suit le casque, marche, et ses bras suivent les manettes.
public class AvatarDocteur : MonoBehaviour
{
    public Animator animator;
    public Transform tete, origine, manetteGauche, manetteDroite;
    public float reculCorps = 0.15f;
    public Vector3 correctionMainGauche, correctionMainDroite;
    // Position du poignet par rapport à la manette (x = vers l'extérieur)
    public Vector3 decalagePoignet = new Vector3(0.035f, -0.035f, -0.12f);
    [Range(0f, 1f)] public float fermetureDoigts = 1f;

    readonly System.Collections.Generic.Dictionary<Transform, Quaternion> repos =
        new System.Collections.Generic.Dictionary<Transform, Quaternion>();

    Transform os_tete;
    Vector3 dernierePosition;
    bool tailleAjustee;

    void Start()
    {
        animator.applyRootMotion = false;
        os_tete = animator.GetBoneTransform(HumanBodyBones.Head);
        dernierePosition = tete.position;
    }

    void Update()
    {
        var deplacement = Vector3.ProjectOnPlane(tete.position - dernierePosition, Vector3.up);
        dernierePosition = tete.position;
        float vitesse = deplacement.magnitude / Mathf.Max(Time.deltaTime, 0.0001f);
        if (vitesse > 8f) vitesse = 0f; // téléportation
        animator.SetFloat("Speed", vitesse, 0.1f, Time.deltaTime);
    }

    void LateUpdate()
    {
        var avant = Vector3.ProjectOnPlane(tete.forward, Vector3.up);
        if (avant.sqrMagnitude < 0.01f) avant = animator.transform.forward;
        avant.Normalize();

        var position = tete.position - avant * reculCorps;
        position.y = origine.position.y;
        animator.transform.SetPositionAndRotation(position, Quaternion.LookRotation(avant));

        // Adapter la taille du Doctor à celle du joueur (une seule fois)
        if (!tailleAjustee)
        {
            float hauteurDocteur = os_tete.position.y - position.y + 0.08f;
            float hauteurJoueur = tete.position.y - position.y;
            if (hauteurDocteur > 0.1f && hauteurJoueur > 0.5f)
            {
                animator.transform.localScale *= Mathf.Clamp(hauteurJoueur / hauteurDocteur, 0.5f, 2f);
                tailleAjustee = true;
            }
        }

        // Placer sa tête sous le casque, même si le pivot du modèle est décalé
        var ecart = tete.position - avant * reculCorps - os_tete.position;
        ecart.y = 0f;
        animator.transform.position += ecart;

        os_tete.localScale = Vector3.zero; // ne pas voir l'intérieur de la tête

        Bras(HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand,
             manetteGauche, -1f, Vector3.right, correctionMainGauche);
        Bras(HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand,
             manetteDroite, 1f, Vector3.left, correctionMainDroite);
    }

    void Bras(HumanBodyBones haut, HumanBodyBones bas, HumanBodyBones bout,
              Transform manette, float cote, Vector3 paume, Vector3 correction)
    {
        var epaule = animator.GetBoneTransform(haut);
        var coude = animator.GetBoneTransform(bas);
        var main = animator.GetBoneTransform(bout);

        var cible = manette.TransformPoint(new Vector3(decalagePoignet.x * cote, decalagePoignet.y, decalagePoignet.z));
        float a = Vector3.Distance(epaule.position, coude.position);
        float b = Vector3.Distance(coude.position, main.position);
        float d = Mathf.Clamp((cible - epaule.position).magnitude, Mathf.Abs(a - b) + 0.01f, a + b - 0.01f);

        // 1. Plier le coude à la bonne distance
        var u = epaule.position - coude.position;
        var v = main.position - coude.position;
        var axe = Vector3.Cross(u, v);
        if (axe.sqrMagnitude < 1e-6f) axe = animator.transform.right;
        float voulu = Mathf.Acos(Mathf.Clamp((a * a + b * b - d * d) / (2f * a * b), -1f, 1f)) * Mathf.Rad2Deg;
        coude.rotation = Quaternion.AngleAxis(voulu - Vector3.Angle(u, v), axe.normalized) * coude.rotation;

        // 2. Diriger le bras vers la manette
        var vers = cible - epaule.position;
        epaule.rotation = Quaternion.FromToRotation(main.position - epaule.position, vers) * epaule.rotation;

        // 3. Garder le coude vers le bas et l'extérieur
        var indice = animator.transform.TransformDirection(new Vector3(cote * 0.6f, -1f, -0.4f));
        var actuel = Vector3.ProjectOnPlane(coude.position - epaule.position, vers);
        var souhaite = Vector3.ProjectOnPlane(indice, vers);
        float angle = Vector3.SignedAngle(actuel, souhaite, vers);
        epaule.rotation = Quaternion.AngleAxis(angle, vers.normalized) * epaule.rotation;

        main.rotation = manette.rotation * Quaternion.LookRotation(paume, Vector3.forward)
                        * Quaternion.Euler(correction);

        FermerDoigts(cote < 0f, main.rotation * paume);
    }

    // Plie les doigts vers la paume, autour de la manette
    void FermerDoigts(bool gauche, Vector3 versPaume)
    {
        var premier = gauche ? HumanBodyBones.LeftIndexProximal : HumanBodyBones.RightIndexProximal;
        float[] angles = { 30f, 50f, 40f };
        // index, majeur, annulaire, auriculaire : 3 os chacun
        for (int i = 0; i < 12; i++)
        {
            var os = animator.GetBoneTransform(premier + i);
            if (os == null || os.childCount == 0) continue;
            if (!repos.ContainsKey(os)) repos[os] = os.localRotation;
            os.localRotation = repos[os];

            var direction = os.GetChild(0).position - os.position;
            var axe = Vector3.Cross(direction, versPaume).normalized;
            os.rotation = Quaternion.AngleAxis(angles[i % 3] * fermetureDoigts, axe) * os.rotation;
        }
    }
}
