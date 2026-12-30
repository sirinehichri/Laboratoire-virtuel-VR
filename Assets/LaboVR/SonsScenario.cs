using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Haptics;

// Retour sonore et vibration du scénario. A ajouter sur PanneauScenario.
[RequireComponent(typeof(ScenarioMicroscope))]
public class SonsScenario : MonoBehaviour
{
    ScenarioMicroscope scenario;
    AudioSource source;
    AudioClip pose, juste, faux;
    bool lamePosee;
    string ancien = "";

    void Start()
    {
        scenario = GetComponent<ScenarioMicroscope>();
        source = gameObject.AddComponent<AudioSource>();
        source.spatialBlend = 0f;
        pose = Note("pose", 500f, 500f);
        juste = Note("juste", 660f, 990f);
        faux = Note("faux", 220f, 160f);
    }

    void Update()
    {
        bool posee = scenario.platine.hasSelection;
        if (posee && !lamePosee) Jouer(pose, 0.4f);
        lamePosee = posee;

        // On lit les textes du panneau pour savoir ce qui vient de se passer
        var textes = string.Join("|", GetComponentsInChildren<Text>().Select(t => t.text));
        if (textes == ancien) return;
        if (Nouveau(textes, "Correct") || Nouveau(textes, "Analyse terminée")) Jouer(juste, 0.6f);
        else if (Nouveau(textes, "Non.") || Nouveau(textes, "Ce n'est pas") || Nouveau(textes, "on commence"))
            Jouer(faux, 1f);
        ancien = textes;
    }

    bool Nouveau(string textes, string mot) => textes.Contains(mot) && !ancien.Contains(mot);

    void Jouer(AudioClip son, float force)
    {
        source.PlayOneShot(son);
        foreach (var manette in FindObjectsByType<HapticImpulsePlayer>(FindObjectsInactive.Exclude))
            manette.SendHapticImpulse(force, 0.15f);
    }

    // Deux notes courtes fabriquées par code : aucun fichier audio à importer
    static AudioClip Note(string nom, float debut, float fin)
    {
        const int taux = 44100;
        var echantillons = new float[taux / 4];
        for (int i = 0; i < echantillons.Length; i++)
        {
            float f = i < echantillons.Length / 2 ? debut : fin;
            float volume = 0.3f * (1f - (float)i / echantillons.Length);
            echantillons[i] = volume * Mathf.Sin(2f * Mathf.PI * f * i / taux);
        }
        var clip = AudioClip.Create(nom, echantillons.Length, 1, taux, false);
        clip.SetData(echantillons, 0);
        return clip;
    }
}
