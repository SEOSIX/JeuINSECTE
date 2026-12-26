using UnityEngine;
using FMODUnity;

public class Chara_Sounds : MonoBehaviour
{
    [SerializeField] private EventReference walk1;
    [SerializeField] private EventReference walk2;
    [SerializeField] private EventReference net;

    public void PlayWalk1()
    {
        RuntimeManager.PlayOneShot(walk1);
    }
    
    public void PlayWalk2()
    {
        RuntimeManager.PlayOneShot(walk2);
    }

    public void PlayNet()
    {
        RuntimeManager.PlayOneShot(net);
    }
}
