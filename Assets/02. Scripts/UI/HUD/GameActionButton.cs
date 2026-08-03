using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GameActionButton : MonoBehaviour
{
    [SerializeField] private Button actionButton;

    private bool restarting;

    public void Restart()
    {
        if (restarting)
        {
            return;
        }

        restarting = true;

        if (actionButton != null)
        {
            actionButton.interactable = false;
        }

        ResumeTime();

        Scene activeScene = SceneManager.GetActiveScene();

        if (activeScene.IsValid() == false)
        {
            restarting = false;

            if (actionButton != null)
            {
                actionButton.interactable = true;
            }

            return;
        }

        if (activeScene.buildIndex >= 0)
        {
            SceneManager.LoadScene(activeScene.buildIndex);
            return;
        }

        SceneManager.LoadScene(activeScene.name);
    }

    public void Resume(GameObject panelToClose)
    {
        if (panelToClose != null)
        {
            panelToClose.SetActive(false);
        }

        ResumeTime();
    }

    public void Resume()
    {
        ResumeTime();
    }

    public void OpenPanel(GameObject panelToOpen)
    {
        if (panelToOpen != null)
        {
            panelToOpen.SetActive(true);
        }

        PauseTime();
    }

    private void ResumeTime()
    {
        Time.timeScale = 1f;
        Time.fixedDeltaTime = 0.02f;
    }

    private void PauseTime()
    {
        Time.timeScale = 0f;
    }
}
