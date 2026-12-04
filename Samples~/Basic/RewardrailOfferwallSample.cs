using System;
using System.Collections;
using RewardrailOfferwall;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>
/// Rewardrail Offerwall, the whole flow. Put it on a GameObject in your first scene, fill in the two fields, and wire
/// your "Earn coins" button to <see cref="OpenOfferwall"/> (or use the on-screen button this sample draws).
///
/// There is no app secret in here, on purpose: your server signs the user. See the plugin README, "3. Open the offerwall".
/// </summary>
public class RewardrailOfferwallSample : MonoBehaviour
{
    [Tooltip("Rewardrail panel › Apps & pages › your app › Keys.")]
    [SerializeField] private string placementKey = "pk_REPLACE_ME";

    [Tooltip("Your own server's endpoint that returns { \"userId\": …, \"timestamp\": …, \"signature\": … } for the signed-in player.")]
    [SerializeField] private string userLinkUrl = "https://your-game-server.example/rewardrail/user-link";

    [SerializeField] private bool drawTestButton = true;

    private string status = "Ready.";
    private bool opening;

    /// <summary>The JSON your server returns. Field names must match.</summary>
    [Serializable]
    private class UserLinkResponse
    {
        public string userId;
        public long timestamp;
        public string signature;
    }

    private void Awake()
    {
        Rewardrail.OnOfferwallShowed += HandleShowed;
        Rewardrail.OnOfferStarted += HandleOfferStarted;
        Rewardrail.OnOfferwallClosed += HandleClosed;
        Rewardrail.OnFailed += HandleFailed;

        Rewardrail.Init(placementKey, new RewardrailOptions
        {
            Fullscreen = false,
            LoaderBackgroundColor = new Color32(0x10, 0x18, 0x28, 0xFF),
        });
    }

    private void OnDestroy()
    {
        Rewardrail.OnOfferwallShowed -= HandleShowed;
        Rewardrail.OnOfferStarted -= HandleOfferStarted;
        Rewardrail.OnOfferwallClosed -= HandleClosed;
        Rewardrail.OnFailed -= HandleFailed;
    }

    /// <summary>Hook your "Earn coins" button here.</summary>
    public void OpenOfferwall()
    {
        if (!opening) StartCoroutine(FetchLinkAndOpen());
    }

    private IEnumerator FetchLinkAndOpen()
    {
        opening = true;
        status = "Asking our server for a signed user link…";

        // A fresh link every time: a signature is good for 15 minutes.
        using (UnityWebRequest request = UnityWebRequest.Get(userLinkUrl))
        {
            // Authenticate the player the way your game already does, e.g.:
            // request.SetRequestHeader("Authorization", "Bearer " + yourSessionToken);
            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                status = "Could not get a user link: " + request.error;
                opening = false;
                yield break;
            }

            UserLinkResponse link = JsonUtility.FromJson<UserLinkResponse>(request.downloadHandler.text);
            if (link == null || !Rewardrail.SetUser(link.userId, link.timestamp, link.signature))
            {
                status = "The server's user link is malformed (see the console).";
                opening = false;
                yield break;
            }
        }

        status = "Opening…";
        Rewardrail.ShowOfferwall();
        opening = false;
    }

    private void HandleShowed()
    {
        status = "Offerwall on screen.";
    }

    private void HandleOfferStarted(string offerId)
    {
        status = "Offer started: " + offerId;
    }

    private void HandleClosed()
    {
        status = "Offerwall closed. Refreshing coins from our server…";
        // Rewards reach YOUR server through the reward callback. Ask it for the new balance here;
        // never add coins in the game itself.
    }

    private void HandleFailed(RewardrailError error)
    {
        status = error.ToString();
        Debug.LogWarning(error);
    }

    private void OnGUI()
    {
        if (!drawTestButton) return;
        float scale = Screen.dpi > 0 ? Screen.dpi / 160f : 1f;
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
        GUILayout.BeginArea(new Rect(16, 16, Screen.width / scale - 32, 200));
        if (GUILayout.Button("Earn coins", GUILayout.Height(48))) OpenOfferwall();
        GUILayout.Label(status);
        GUILayout.EndArea();
    }
}
