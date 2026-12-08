using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

// Legacy type and callback names preserve existing Unity scene references.
public class GoogleSheetsAPI : MonoBehaviour
{
    [Tooltip("Site origin, e.g. https://your-site.example")]
    public string siteUrl = "";
    public string gameSlug = "slime-dodge";
    public float requestTimeout = 10f;

    public Action<string> onGetLeaderboard;
    public Action<bool> onPostResult;
    public string LastSubmissionStatus { get; private set; }
    public string LastSubmissionError { get; private set; }
    public bool RunReady => !string.IsNullOrEmpty(runId);
    private string runId;

    public void GetLeaderboard() => StartCoroutine(FetchLeaderboard());
    public void BeginRun() => StartCoroutine(OpenRun());
    public void PostScore(string playerName, int score, float durationSeconds) =>
        StartCoroutine(SubmitRun(playerName, score, durationSeconds));

    private string Endpoint(string route) => siteUrl.TrimEnd('/') + "/api/" + route;

    private IEnumerator FetchLeaderboard()
    {
        if (string.IsNullOrWhiteSpace(siteUrl))
        {
            onGetLeaderboard?.Invoke(null);
            yield break;
        }
        using var request = UnityWebRequest.Get(Endpoint("leaderboard?limit=5&game=" + UnityWebRequest.EscapeURL(gameSlug)));
        request.timeout = Mathf.CeilToInt(requestTimeout);
        yield return request.SendWebRequest();
        onGetLeaderboard?.Invoke(request.result == UnityWebRequest.Result.Success ? request.downloadHandler.text : null);
    }

    private IEnumerator OpenRun()
    {
        runId = null;
        if (string.IsNullOrWhiteSpace(siteUrl))
            yield break;

        using var request = MakePost("runs", JsonUtility.ToJson(new RunStart { game = gameSlug }));
        yield return request.SendWebRequest();

        if (request.result == UnityWebRequest.Result.Success)
            runId = ReadResponse<RunToken>(request)?.runId;
    }

    private IEnumerator SubmitRun(string playerName, int score, float durationSeconds)
    {
        LastSubmissionError = null;
        LastSubmissionStatus = null;
        if (!RunReady)
        {
            LastSubmissionError = "A score token is unavailable for this run.";
            onPostResult?.Invoke(false);
            yield break;
        }
        var payload = new Submission
        {
            name = playerName,
            score = score,
            durationSeconds = durationSeconds,
            runId = runId
        };
        using var request = MakePost("scores?game=" + UnityWebRequest.EscapeURL(gameSlug), JsonUtility.ToJson(payload));
        yield return request.SendWebRequest();
        bool success = request.result == UnityWebRequest.Result.Success;
        if (success)
        {
            LastSubmissionStatus = ReadResponse<SubmissionResponse>(request)?.status;
            success = !string.IsNullOrEmpty(LastSubmissionStatus);
        }
        else
            LastSubmissionError = request.responseCode > 0
                ? ReadResponse<SubmissionResponse>(request)?.error ?? request.error
                : request.error;
        onPostResult?.Invoke(success);
    }

    private static T ReadResponse<T>(UnityWebRequest request) where T : class
    {
        try { return JsonUtility.FromJson<T>(request.downloadHandler.text); }
        catch (ArgumentException) { return null; }
    }

    private UnityWebRequest MakePost(string route, string json)
    {
        var request = new UnityWebRequest(Endpoint(route), "POST");
        request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json));
        request.downloadHandler = new DownloadHandlerBuffer();
        request.SetRequestHeader("Content-Type", "application/json");
        request.timeout = Mathf.CeilToInt(requestTimeout);
        return request;
    }

    [Serializable] public class ScoreData { public string name; public int score; }
    [Serializable] private class RunStart { public string game; }
    [Serializable] private class RunToken { public string runId; }
    [Serializable] private class Submission : ScoreData { public float durationSeconds; public string runId; }
    [Serializable] private class SubmissionResponse { public string status; public string error; }
}