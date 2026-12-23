using UnityEngine;
using FMODUnity;

public class Menu_Sounds : MonoBehaviour
{
    [SerializeField] private EventReference open;
    [SerializeField] private EventReference close;
    [SerializeField] private EventReference page;

    public void PlayOpenSound()
    {
        RuntimeManager.PlayOneShot(open);
    }

    public void PlayCloseSound()
    {
        RuntimeManager.PlayOneShot(close);
    }
    
    public void PlayPageSound()
    {
        RuntimeManager.PlayOneShot(page);
    }
}
