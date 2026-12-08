using UnityEngine;

public class MicroscopeSampleInfo : MonoBehaviour
{
    [SerializeField] private string sampleName = "Cellule animale";
    [SerializeField, TextArea(3, 8)] private string description = "Une cellule animale contient une membrane, un noyau et des organites.";

    public string SampleName => sampleName;
    public string Description => description;

    public void SetSample(string name, string sampleDescription)
    {
        sampleName = name;
        description = sampleDescription;
    }
}
