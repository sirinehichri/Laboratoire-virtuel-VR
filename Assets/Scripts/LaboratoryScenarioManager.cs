using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

public enum EtapeScenario
{
    Introduction,
    Deplacement,
    Manipulation,
    Analyse,
    Observation,
    Incident,
    Fin
}

/// <summary>
/// Gestionnaire central du scénario (machine à états) :
/// Introduction -> Déplacement -> Manipulation -> Analyse -> Observation -> Incident -> Fin (rejouable).
///
/// MODE DOCTOR JOUEUR (si un DoctorPlayerController existe) : le joueur marche au clavier avec la caméra dans les yeux
/// du Doctor. Il va à la table (auto), prélève l'échantillon (E), va au microscope et observe (E), puis le malaise
/// se déclenche (après l'observation ou avec Entrée).
/// MODE AUTOMATIQUE (sinon) : comme avant, le Doctor marche tout seul avec le NavMesh.
/// </summary>
public class LaboratoryScenarioManager : MonoBehaviour
{
    [Header("Acteurs")]
    [SerializeField] private DoctorPlayerController joueur;
    [SerializeField] private DeplacementDoctor doctor;
    [SerializeField] private DoctorReactionController reaction;
    [SerializeField] private BacteriaVisualizationController bacteries;
    [SerializeField] private MicroscopeObservationController observation;
    [SerializeField] private UIDocument document;

    [Header("Lieux (modifiables dans la scène)")]
    [SerializeField] private Transform tableExperience;
    [SerializeField] private Transform posteMicroscope;

    [Header("Mode Doctor joueur")]
    [Tooltip("Distance (mètres, à plat) à laquelle le joueur est « arrivé » à un lieu.")]
    [SerializeField] private float rayonLieu = 1.6f;
    [SerializeField] private Key toucheAction = Key.E;
    [Tooltip("Hauteur (mètres) au-dessus de la base du microscope que le regard vise pendant l'observation.")]
    [SerializeField] private float hauteurRegardMicroscope = 0.9f;

    [Header("Durées (secondes)")]
    [SerializeField] private float delaiDeplacementMax = 25f;
    [SerializeField] private float dureeAnalyse = 4f;
    [SerializeField] private float dureeObservation = 25f;

    [Header("Textes - mode automatique")]
    [TextArea(2, 4)] [SerializeField] private string texteIntroduction = "Le laboratoire est actif. Explorez, puis cliquez sur « Étape suivante » (ou Entrée) pour lancer l'expérience.";
    [TextArea(2, 4)] [SerializeField] private string texteDeplacement = "Le docteur se dirige vers la table d'expérience.";
    [TextArea(2, 4)] [SerializeField] private string texteManipulation = "Prenez un échantillon, placez-le dans la zone d'analyse, puis cliquez sur « Étape suivante » pour déclencher l'expérience.";
    [TextArea(2, 4)] [SerializeField] private string texteAnalyse = "Contamination en cours. Le docteur va vers le microscope.";
    [TextArea(2, 4)] [SerializeField] private string texteObservation = "Observez les bactéries. Zoomez avec + / - ou les boutons. Échap pour quitter l'observation.";

    [Header("Textes - mode Doctor joueur")]
    [TextArea(2, 4)] [SerializeField] private string texteIntroductionJoueur = "Tu es le docteur. Marche avec ZQSD ou les flèches (Maj = courir), clic droit maintenu + souris pour regarder. Appuie sur Entrée pour lancer l'expérience.";
    [TextArea(2, 4)] [SerializeField] private string texteDeplacementJoueur = "Va jusqu'à la table d'expérience.";
    [TextArea(2, 4)] [SerializeField] private string texteManipulationJoueur = "Tu es à la table. Appuie sur E pour prélever l'échantillon.";
    [TextArea(2, 4)] [SerializeField] private string texteAnalyseJoueur = "Contamination en cours. Va jusqu'au microscope, puis appuie sur E pour observer.";
    [TextArea(2, 4)] [SerializeField] private string texteObservationJoueur = "Regarde dans l'oculaire. Zoome avec + / - ou les boutons. Entrée pour continuer.";

    [Header("Textes - communs")]
    [TextArea(2, 4)] [SerializeField] private string texteIncident = "Le docteur ne se sent pas bien...";
    [TextArea(2, 4)] [SerializeField] private string texteFin = "Résultat : la contamination bactérienne a provoqué un malaise du docteur. Cliquez sur « Recommencer » pour rejouer.";

    public EtapeScenario Etape { get; private set; }
    public System.Action<EtapeScenario> EtapeChangee;

    private float chrono;
    private Vector3 positionActeurInitiale;
    private Quaternion rotationActeurInitiale;
    private VisualElement racineLiee;
    private Label labelEtape;
    private Label labelMessage;
    private bool arriveeSignalee;
    private bool indiceAffiche;
    private string messageCourant = "";

    private bool ModeJoueur
    {
        get { return joueur != null && joueur.isActiveAndEnabled; }
    }

    private Transform Acteur
    {
        get
        {
            if (joueur != null) return joueur.transform;
            return doctor != null ? doctor.transform : null;
        }
    }

    private void Awake()
    {
        if (joueur == null) joueur = FindAnyObjectByType<DoctorPlayerController>();
        if (doctor == null) doctor = FindAnyObjectByType<DeplacementDoctor>();

        if (reaction == null)
        {
            if (joueur != null) reaction = joueur.GetComponent<DoctorReactionController>();
            if (reaction == null && doctor != null) reaction = doctor.GetComponent<DoctorReactionController>();
            if (reaction == null) reaction = FindAnyObjectByType<DoctorReactionController>();
        }

        if (bacteries == null) bacteries = FindAnyObjectByType<BacteriaVisualizationController>();
        if (observation == null) observation = FindAnyObjectByType<MicroscopeObservationController>();
    }

    private void Start()
    {
        Transform acteur = Acteur;
        if (acteur != null)
        {
            positionActeurInitiale = acteur.position;
            rotationActeurInitiale = acteur.rotation;
        }

        EntrerDans(EtapeScenario.Introduction);
    }

    private void Update()
    {
        LierInterface();

        if (Keyboard.current != null && Keyboard.current.enterKey.wasPressedThisFrame)
            Suivant();

        chrono += Time.deltaTime;

        if (ModeJoueur)
            MettreAJourModeJoueur();
        else
            MettreAJourModeAutomatique();
    }

    private void MettreAJourModeAutomatique()
    {
        switch (Etape)
        {
            case EtapeScenario.Deplacement:
                if (DoctorArrive(tableExperience)) EntrerDans(EtapeScenario.Manipulation);
                break;

            case EtapeScenario.Analyse:
                if (chrono >= dureeAnalyse && DoctorArrive(posteMicroscope)) EntrerDans(EtapeScenario.Observation);
                break;

            case EtapeScenario.Observation:
                if (chrono >= dureeObservation) EntrerDans(EtapeScenario.Incident);
                break;

            case EtapeScenario.Incident:
                if (reaction == null || reaction.EtatActuel == DoctorReactionController.Etat.Inconscient)
                    EntrerDans(EtapeScenario.Fin);
                break;
        }
    }

    private void MettreAJourModeJoueur()
    {
        bool action = Keyboard.current != null && Keyboard.current[toucheAction].wasPressedThisFrame;

        switch (Etape)
        {
            case EtapeScenario.Deplacement:
                if (Proche(tableExperience)) EntrerDans(EtapeScenario.Manipulation);
                break;

            case EtapeScenario.Manipulation:
                if (Proche(tableExperience) && action) EntrerDans(EtapeScenario.Analyse);
                break;

            case EtapeScenario.Analyse:
                if (Proche(posteMicroscope))
                {
                    if (!indiceAffiche)
                    {
                        indiceAffiche = true;
                        AfficherMessage("Appuie sur E pour regarder dans le microscope.");
                    }

                    if (action) EntrerDans(EtapeScenario.Observation);
                }
                break;

            case EtapeScenario.Observation:
                if (chrono >= dureeObservation) EntrerDans(EtapeScenario.Incident);
                break;

            case EtapeScenario.Incident:
                if (reaction == null || reaction.EtatActuel == DoctorReactionController.Etat.Inconscient)
                    EntrerDans(EtapeScenario.Fin);
                break;
        }
    }

    /// <summary>Bouton « Étape suivante » / touche Entrée.</summary>
    public void Suivant()
    {
        switch (Etape)
        {
            case EtapeScenario.Introduction: EntrerDans(EtapeScenario.Deplacement); break;
            case EtapeScenario.Deplacement: if (ModeJoueur) EntrerDans(EtapeScenario.Manipulation); break;
            case EtapeScenario.Manipulation: EntrerDans(EtapeScenario.Analyse); break;
            case EtapeScenario.Analyse: if (ModeJoueur) EntrerDans(EtapeScenario.Observation); break;
            case EtapeScenario.Observation: EntrerDans(EtapeScenario.Incident); break;
            case EtapeScenario.Fin: Recommencer(); break;
        }
    }

    public void Recommencer()
    {
        EntrerDans(EtapeScenario.Introduction);
    }

    public void AfficherMessage(string message)
    {
        messageCourant = message;
        if (labelMessage != null)
            labelMessage.text = message;
    }

    public string RepliqueDocteur()
    {
        switch (Etape)
        {
            case EtapeScenario.Introduction: return "Docteur : Bienvenue au laboratoire. Prêt pour l'expérience ?";
            case EtapeScenario.Deplacement: return "Docteur : J'arrive à la table.";
            case EtapeScenario.Manipulation: return "Docteur : Placez l'échantillon dans la zone d'analyse.";
            case EtapeScenario.Analyse: return "Docteur : Je vais observer ça au microscope.";
            case EtapeScenario.Observation: return "Docteur : Ces bactéries ont l'air nombreuses...";
            case EtapeScenario.Incident: return "Docteur : Je ne me sens pas bien...";
            default: return "";
        }
    }

    private void EntrerDans(EtapeScenario etape)
    {
        Etape = etape;
        chrono = 0f;
        arriveeSignalee = false;
        indiceAffiche = false;

        bool joueurActif = ModeJoueur;

        switch (etape)
        {
            case EtapeScenario.Introduction:
                if (observation != null) observation.SetObservationActive(false);
                if (bacteries != null) bacteries.Nettoyer();
                if (reaction != null) reaction.Reanimer();

                if (joueurActif)
                {
                    joueur.Reinitialiser(positionActeurInitiale, rotationActeurInitiale);
                }
                else if (doctor != null)
                {
                    doctor.Arreter();
                    doctor.TeleporterVers(positionActeurInitiale);
                    doctor.transform.rotation = rotationActeurInitiale;
                }

                Afficher(1, joueurActif ? texteIntroductionJoueur : texteIntroduction);
                break;

            case EtapeScenario.Deplacement:
                if (!joueurActif && doctor != null && tableExperience != null) doctor.AllerVers(tableExperience.position);
                Afficher(2, joueurActif ? texteDeplacementJoueur : texteDeplacement);
                break;

            case EtapeScenario.Manipulation:
                if (!joueurActif && doctor != null)
                {
                    doctor.Arreter();
                    if (tableExperience != null) doctor.RegarderVers(tableExperience.position + tableExperience.forward);
                }

                Afficher(3, joueurActif ? texteManipulationJoueur : texteManipulation);
                break;

            case EtapeScenario.Analyse:
                if (bacteries != null) bacteries.Contaminer();
                if (!joueurActif && doctor != null && posteMicroscope != null) doctor.AllerVers(posteMicroscope.position);
                Afficher(4, joueurActif ? texteAnalyseJoueur : texteAnalyse);
                break;

            case EtapeScenario.Observation:
                if (joueurActif)
                {
                    joueur.Verrouiller(true);
                    if (posteMicroscope != null)
                        joueur.RegarderVers(posteMicroscope.position + Vector3.up * hauteurRegardMicroscope);
                }
                else if (doctor != null)
                {
                    doctor.Arreter();
                    if (posteMicroscope != null) doctor.RegarderVers(posteMicroscope.position + posteMicroscope.forward);
                }

                if (observation != null) observation.SetObservationActive(true);
                Afficher(5, joueurActif ? texteObservationJoueur : texteObservation);
                break;

            case EtapeScenario.Incident:
                if (observation != null) observation.SetObservationActive(false);
                if (joueurActif) joueur.PreparerChute();
                if (reaction != null) reaction.DeclencherMalaise();
                Afficher(6, texteIncident);
                break;

            case EtapeScenario.Fin:
                Afficher(7, texteFin);
                break;
        }

        if (EtapeChangee != null)
            EtapeChangee(etape);
    }

    /// <summary>Mode joueur : vrai quand le Doctor est à moins de rayonLieu du lieu (distance à plat).</summary>
    private bool Proche(Transform lieu)
    {
        if (lieu == null || joueur == null) return true;

        Vector3 a = joueur.transform.position;
        Vector3 b = lieu.position;
        a.y = 0f;
        b.y = 0f;
        return Vector3.Distance(a, b) <= rayonLieu;
    }

    /// <summary>Mode automatique : vrai quand le Doctor est arrivé ; si le NavMesh manque ou que le délai est dépassé, il est téléporté.</summary>
    private bool DoctorArrive(Transform lieu)
    {
        if (doctor == null || lieu == null) return true;

        if (doctor.Arrive) return true;

        if (chrono >= delaiDeplacementMax)
        {
            if (!arriveeSignalee)
            {
                Debug.LogWarning("[Scénario] Le Doctor n'a pas atteint « " + lieu.name + " » (NavMesh non baké ?). Il est téléporté.");
                arriveeSignalee = true;
            }

            doctor.TeleporterVers(lieu.position);
            return true;
        }

        return false;
    }

    private void Afficher(int numero, string message)
    {
        if (labelEtape != null)
            labelEtape.text = "Étape " + numero + "/7 : " + Etape;

        AfficherMessage(message);
    }

    private void LierInterface()
    {
        if (document == null) return;

        VisualElement racine = document.rootVisualElement;
        if (racine == null || racine == racineLiee) return;

        racineLiee = racine;
        labelEtape = racine.Q<Label>("EtapeScenario");
        labelMessage = racine.Q<Label>("MessageScenario");

        Button suivant = racine.Q<Button>("BoutonScenarioSuivant");
        if (suivant != null) suivant.clicked += Suivant;

        Button recommencer = racine.Q<Button>("BoutonScenarioRecommencer");
        if (recommencer != null) recommencer.clicked += Recommencer;

        if (labelMessage != null) labelMessage.text = messageCourant;
        if (labelEtape != null) labelEtape.text = "Étape " + ((int)Etape + 1) + "/7 : " + Etape;
    }
}
