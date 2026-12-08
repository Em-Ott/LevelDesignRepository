using System.Collections.Generic;
using UnityEngine;

public class WalkingSoundSFX : MonoBehaviour
{
    public List<AudioClip> audioClips;
    public AudioClip currentClip { get; set; } // 0 = tile, 1 = floor, 2 = carpet

    private void OnTriggerEnter(Collider other)
    {
        // Check if the object entering the trigger has a specific tag
        if (other.gameObject.name == "Carpet")
        {
            //currentClip = audioClips[2];
            Debug.Log("On Carpet");

        }
    }

    private void OnTriggerExit(Collider other)
    {
        // Check if the object entering the trigger has a specific tag
        if (other.gameObject.name == "Carpet")
        {
            //currentClip = audioClips[1];
            Debug.Log("Off Carpet");

        }
    }
}
