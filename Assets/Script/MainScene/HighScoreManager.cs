using System;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class HighScoreManager : MonoBehaviour
{
    [Header("UI References")]
    public GameObject deathCanvas;
    public GameObject darkPanel;
    public GameObject boxPanel;
    public TextMeshProUGUI textYouDied;
    public TextMeshProUGUI textHighScore;
    public TextMeshProUGUI textPoints;
    public TMP_InputField nameInputField;
    public GameObject nameEntryPanel;
    public GameObject buttonRetry;
    public GameObject buttonMenu;

    [Header("Online Score API")]
    public GoogleSheetsAPI googleSheetAPI;

    private GoogleSheetsAPI.ScoreData[] onlineScores;
    private int pendingScore;
    private float runDuration;
    private bool maySubmit;
    private bool submitting;
    private string panelMessage;

    public void BeginRun() => googleSheetAPI?.BeginRun();

    private void Start()
    {
        if (googleSheetAPI != null)
        {
            googleSheetAPI.onGetLeaderboard += OnLeaderboardReceived;
            googleSheetAPI.onPostResult += OnScoreSubmitted;
            if (MainMenuLeaderboard.cachedLeaderboard?.Count > 0)
                onlineScores = MainMenuLeaderboard.cachedLeaderboard.OrderByDescending(score => score.score).Take(5).ToArray();
            googleSheetAPI.GetLeaderboard();
        }

        if (nameInputField != null)
            nameInputField.onSubmit.AddListener(ConfirmNameOnEnter);
    }

    private void OnDestroy()
    {
        if (googleSheetAPI != null)
        {
            googleSheetAPI.onGetLeaderboard -= OnLeaderboardReceived;
            googleSheetAPI.onPostResult -= OnScoreSubmitted;
        }
        if (nameInputField != null)
            nameInputField.onSubmit.RemoveListener(ConfirmNameOnEnter);
    }

    private void ConfirmNameOnEnter(string _) => ConfirmName();

    private void OnLeaderboardReceived(string json)
    {
        if (string.IsNullOrEmpty(json))
            return;
        try
        {
            onlineScores = JsonHelper.FromJson<GoogleSheetsAPI.ScoreData>(json)
                .Where(score => score.score > 0).OrderByDescending(score => score.score).Take(5).ToArray();
            MainMenuLeaderboard.cachedLeaderboard = onlineScores.ToList();
            if (panelMessage != null) DisplayScores(panelMessage);
        }
        catch (Exception error)
        {
            Debug.LogWarning("Could not load leaderboard: " + error.Message);
        }
    }

    public void ShowPanel(int finalScore, float durationSeconds)
    {
        OpenPanel("YOU DIED");
        pendingScore = finalScore;
        runDuration = durationSeconds;
        maySubmit = finalScore > 0 && googleSheetAPI != null && googleSheetAPI.RunReady;
        nameEntryPanel.SetActive(maySubmit);
        DisplayScores(maySubmit ? "Enter your name to submit your run." : "Run score: " + finalScore);
    }

    public void ConfirmName()
    {
        if (!maySubmit || submitting)
            return;
        string playerName = nameInputField.text.Trim();
        if (playerName.Length == 0)
        {
            DisplayScores("Enter a player name.");
            return;
        }
        submitting = true;
        DisplayScores("Submitting your run…");
        googleSheetAPI.PostScore(playerName, pendingScore, runDuration);
    }

    private void OnScoreSubmitted(bool success)
    {
        submitting = false;
        if (!success)
        {
            DisplayScores(googleSheetAPI.LastSubmissionError ?? "Could not submit your score.");
            return;
        }
        maySubmit = false;
        nameEntryPanel.SetActive(false);
        string status = googleSheetAPI.LastSubmissionStatus;
        DisplayScores(status == "pending" ? "Run submitted for review." :
            status == "hidden" ? "This run is hidden." : "Run submitted.");
        googleSheetAPI.GetLeaderboard();
    }

    private void OpenPanel(string heading)
    {
        deathCanvas.SetActive(true);
        darkPanel.SetActive(true);
        boxPanel.SetActive(true);
        textYouDied.text = heading;
        textHighScore.text = "HIGHSCORES";
        buttonRetry.SetActive(true);
        buttonMenu.SetActive(true);
    }

    private void DisplayScores(string message)
{
    panelMessage = message;
    textPoints.text = message;

    // Hide the leaderboard during name registration
    // and score submission.
    if (maySubmit || submitting)
        return;

    if (onlineScores == null)
        return;

    for (int i = 0; i < onlineScores.Length; i++)
    {
        textPoints.text +=
            $"\n{i + 1}. {onlineScores[i].name} - {onlineScores[i].score}";
    }
}

    public void RetryGame()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void ReturnToMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("MainMenu");
    }

    public void ForceDebugScore(int score)
    {
        OpenPanel("DEBUG RUN");
        maySubmit = false;
        nameEntryPanel.SetActive(false);
        DisplayScores("Debug score: " + score);
    }
}