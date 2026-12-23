using System;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class MainMenu : MonoBehaviour
{
    [Header("Scene Settings")]
    [SerializeField] private string gameplaySceneName;

    [Header("Menu Buttons")]
    [SerializeField] private Button continueButton;

    [Header("Confirmation Panel")]
    [SerializeField] private GameObject newDemoConfirmationPanel;

    private bool isLoading;

    private string SavePath =>
        Path.Combine(
            Application.persistentDataPath,
            "savegame.json"
        );

    private string BackupPath =>
        Path.Combine(
            Application.persistentDataPath,
            "savegame_backup.json"
        );

    private string TemporaryPath =>
        Path.Combine(
            Application.persistentDataPath,
            "savegame_temp.json"
        );

    private void Start()
    {
        if (newDemoConfirmationPanel != null)
            newDemoConfirmationPanel.SetActive(false);

        RefreshButtons();
    }

    private bool HasSave()
    {
        return File.Exists(SavePath) ||
               File.Exists(BackupPath);
    }

    private void RefreshButtons()
    {
        if (continueButton != null)
        {
            continueButton.interactable = HasSave();
        }
    }

    public void NewDemo()
    {
        if (isLoading)
            return;

        if (HasSave())
        {
            if (newDemoConfirmationPanel != null)
            {
                newDemoConfirmationPanel.SetActive(true);
            }
            else
            {
                Debug.LogError(
                    "New Demo confirmation panel is missing!"
                );
            }

            return;
        }

        ConfirmNewDemo();
    }

    public void ConfirmNewDemo()
    {
        if (isLoading || !IsGameSceneValid())
            return;

        try
        {
            ArchiveExistingSave();

            if (newDemoConfirmationPanel != null)
                newDemoConfirmationPanel.SetActive(false);

            LoadGameplay();
        }
        catch (Exception exception)
        {
            Debug.LogError(
                "Unable to start new demo: " +
                exception.Message
            );

            RefreshButtons();
        }
    }

    public void CancelNewDemo()
    {
        if (newDemoConfirmationPanel != null)
            newDemoConfirmationPanel.SetActive(false);
    }

    public void ContinueDemo()
    {
        if (isLoading || !HasSave())
            return;

        LoadGameplay();
    }

    private void ArchiveExistingSave()
    {
        string[] paths =
        {
            SavePath,
            BackupPath,
            TemporaryPath
        };

        bool hasFiles = false;

        foreach (string path in paths)
        {
            if (File.Exists(path))
            {
                hasFiles = true;
                break;
            }
        }

        if (!hasFiles)
            return;

        string archiveFolder = Path.Combine(
            Application.persistentDataPath,
            "PreviousDemoSaves",
            Guid.NewGuid().ToString()
        );

        Directory.CreateDirectory(archiveFolder);

        // Preserve previous progress before clearing it.
        foreach (string path in paths)
        {
            if (File.Exists(path))
            {
                File.Copy(
                    path,
                    Path.Combine(
                        archiveFolder,
                        Path.GetFileName(path)
                    )
                );
            }
        }

        // Clear the active save files.
        foreach (string path in paths)
        {
            if (File.Exists(path))
                File.Delete(path);
        }
    }

    private bool IsGameSceneValid()
    {
        if (string.IsNullOrEmpty(gameplaySceneName) ||
            !Application.CanStreamedLevelBeLoaded(
                gameplaySceneName))
        {
            Debug.LogError("Gameplay scene is missing!");
            return false;
        }

        return true;
    }

    private void LoadGameplay()
    {
        if (isLoading || !IsGameSceneValid())
            return;

        isLoading = true;

        Time.timeScale = 1f;

        SceneManager.LoadScene(gameplaySceneName);
    }

    public void QuitGame()
    {
        Application.Quit();

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}