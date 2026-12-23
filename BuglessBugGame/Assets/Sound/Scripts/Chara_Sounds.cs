using UnityEngine;
using FMODUnity;

public class Chara_Sounds : MonoBehaviour
{
    [SerializeField] private EventReference walking;
    [SerializeField] private EventReference net;

    public void PlayWalking()
    {
        RuntimeManager.PlayOneShot(walking);
    }

    public void PlayNet()
    {
        RuntimeManager.PlayOneShot(net);
    }
}
