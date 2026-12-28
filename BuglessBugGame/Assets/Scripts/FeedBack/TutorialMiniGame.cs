using System.Collections;
using TMPro;
using UnityEngine;

public class TutorialMiniGame : MonoBehaviour
{
    [SerializeField] private GameObject tutoPrefab;
    [SerializeField] private TMP_Text countdownText;
    [SerializeField] private int loopCount = 2;

    public IEnumerator Tutorial(InsectData data, MiniGameManager manager)
    {
        tutoPrefab.SetActive(true);
        Animator tutoAnimator = tutoPrefab.GetComponent<Animator>();

        yield return null;
        while (tutoAnimator.IsInTransition(0))
            yield return null;

        AnimatorStateInfo stateInfo = tutoAnimator.GetCurrentAnimatorStateInfo(0);
        int baseStateHash = stateInfo.fullPathHash;

        while (true)
        {
            stateInfo = tutoAnimator.GetCurrentAnimatorStateInfo(0);

            if (stateInfo.fullPathHash != baseStateHash && !tutoAnimator.IsInTransition(0))
                break;

            if (stateInfo.normalizedTime >= loopCount)
                break;

            yield return null;
        }
        tutoPrefab.SetActive(false);

        yield return StartCoroutine(PlayCountdown());


        MiniGameUI ui = GetComponent<MiniGameUI>();
        ui.SetupMovements(data.typeMiniGame);

        if (ui.aiMovements != null)
        {
            ui.aiMovements.InitializeInsect(manager);
        }
    }

    private IEnumerator PlayCountdown()
    {
        if (countdownText != null)
            countdownText.gameObject.SetActive(true);

        string[] steps = { "3", "2", "1", "GO!" };
        foreach (string step in steps)
        {
            if (countdownText != null)
                countdownText.text = step;

            yield return new WaitForSeconds(1f);
        }

        if (countdownText != null)
            countdownText.gameObject.SetActive(false);
    }
}