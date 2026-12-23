
using UnityEngine;

public class EvolutionLocation : MonoBehaviour
{
    [Header("Location Information")]
    [SerializeField] private string locationID;
    [SerializeField] private string locationName;

    [Header("Evolution Position")]
    [SerializeField] private Transform evolutionPoint;

    public Transform EvolutionPoint => evolutionPoint;
    [Header("Evolution UI")]
    [SerializeField] private EvolutionUI evolutionUI;

    [Header("Evolution Stone Audio")]
    [SerializeField] private bool playAmbientSound = true;

    private AudioSource evolutionLoopSource;
    public string LocationID => locationID;
    public string LocationName => locationName;

    public Vector3 EvolutionPosition =>
        evolutionPoint != null
        ? evolutionPoint.position
        : transform.position;

    private void Start()
    {
        StartAmbientSound();
    }

    private void OnEnable()
    {
        StartAmbientSound();
    }

    private void StartAmbientSound()
    {
        if (!playAmbientSound)
            return;

        if (evolutionLoopSource != null)
            return;

        if (AudioManager.Instance == null)
            return;

        evolutionLoopSource =
            AudioManager.Instance.PlayLoop(
                SoundType.EvolutionLoop,
                EvolutionPosition
            );

        if (evolutionLoopSource != null)
        {
            evolutionLoopSource.spatialBlend = 1f;
            evolutionLoopSource.dopplerLevel = 0f;
            evolutionLoopSource.spread = 0f;

            evolutionLoopSource.rolloffMode =
                AudioRolloffMode.Linear;

            evolutionLoopSource.minDistance = 2f;
            evolutionLoopSource.maxDistance = 15f;
        }
    }

    private void OnDisable()
    {
        if (evolutionLoopSource != null &&
            AudioManager.Instance != null)
        {
            AudioManager.Instance.StopLoop(
                evolutionLoopSource
            );
        }

        evolutionLoopSource = null;
    }
    public void Interact()
    {
        if (evolutionUI == null)
        {
            Debug.LogError("Evolution UI is missing!");
            return;
        }

        evolutionUI.Open(this);
    }
}
