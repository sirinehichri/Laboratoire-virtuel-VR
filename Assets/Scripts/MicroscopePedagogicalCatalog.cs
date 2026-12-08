using UnityEngine;

public class MicroscopePedagogicalCatalog : MonoBehaviour
{
    [System.Serializable]
    public class SampleEntry
    {
        public string name;
        [TextArea(2, 6)] public string description;
        public GameObject visual;
    }

    [SerializeField] private SampleEntry[] samples;
    [SerializeField] private int selectedIndex;

    public SampleEntry SelectedSample => samples != null && samples.Length > 0
        ? samples[Mathf.Clamp(selectedIndex, 0, samples.Length - 1)]
        : null;

    private void Awake()
    {
        if (samples == null || samples.Length == 0)
        {
            samples = new[]
            {
                new SampleEntry { name = "Cellule animale", description = "Membrane, noyau et mitochondries." },
                new SampleEntry { name = "Cellule végétale", description = "Membrane, paroi pectocellulosique, vacuole centrale et chloroplastes." },
                new SampleEntry { name = "Bactérie", description = "Micro-organisme unicellulaire dépourvu de noyau organisé." }
            };
        }

        ApplySelectedIndex(0);
    }

    public void SelectNext()
    {
        if (samples == null || samples.Length == 0) return;
        ApplySelectedIndex((selectedIndex + 1) % samples.Length);
    }

    public void SelectPrevious()
    {
        if (samples == null || samples.Length == 0) return;
        ApplySelectedIndex((selectedIndex - 1 + samples.Length) % samples.Length);
    }

    public void SelectIndex(int index)
    {
        ApplySelectedIndex(index);
    }

    private void ApplySelectedIndex(int index)
    {
        if (samples == null || samples.Length == 0) return;

        selectedIndex = Mathf.Clamp(index, 0, samples.Length - 1);
        for (int i = 0; i < samples.Length; i++)
        {
            if (samples[i].visual != null)
                samples[i].visual.SetActive(i == selectedIndex);
        }
    }
}
