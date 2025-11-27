using System.Collections;
using System.Xml;
using TikTokLiveSharp.Client;
using TikTokLiveSharp.Events;
using TikTokLiveSharp.Events.Objects;
using TikTokLiveSharp.Models.Protobuf.Objects;
using TikTokLiveUnity;
using TikTokLiveUnity.Utils;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using TikTokPic = TikTokLiveSharp.Events.Objects.Picture;
using UIImg = UnityEngine.UI.Image;

public class WordleTiktokReceiver : MonoBehaviour
{
    public WordleManager wordleManager;

    [Header("StatusPanel")]
    [SerializeField] private TMP_Text txtStatusPanel;
    [SerializeField] private TMP_Text txtStatusHostId;
    [SerializeField] private TMP_InputField ifHostId;
    [SerializeField] private TMP_InputField ifRoomId;
    [SerializeField] private Button btnConnect;

    [SerializeField] private GameObject rowPrefab;
    [SerializeField] private float timeToLive = 3f;
    [SerializeField] private ScrollRect scrComment;

    private TikTokLiveManager mgr => TikTokLiveManager.Instance;

    // ------------------------------------------------------
    private IEnumerator Start()
    {
        btnConnect.onClick.AddListener(OnClick_Connect);
        mgr.OnConnected += ConnectStatusChange;
        mgr.OnDisconnected += ConnectStatusChange;
        mgr.OnChatMessage += OnComment;

        // Wait so autoconnect doesn’t cause problems
        for (int i = 0; i < 3; i++)
            yield return null;

        UpdateStatus();
    }

    private void OnDestroy()
    {
        btnConnect.onClick.RemoveListener(OnClick_Connect);
        if (!TikTokLiveManager.Exists) return;

        mgr.OnConnected -= ConnectStatusChange;
        mgr.OnDisconnected -= ConnectStatusChange;
        mgr.OnChatMessage -= OnComment;
    }

    // ------------------------------------------------------
    // HANDLE CHAT COMMENT
    // ------------------------------------------------------
    private void OnComment(TikTokLiveClient sender, Chat comment)
    {
        if (comment == null || comment.Sender == null)
            return;

   
        // Display message in chat feed
        DisplayChatComment(comment, comment.Sender.UniqueId);
       
        // ✔ USE UNIQUE ID
        string uniqueID = comment.Sender.UniqueId;
        string rawMessage = comment.Message.Trim().ToLower();

        // Clean message (remove emojis, symbols)
        string cleanMessage = FilterToLetters(rawMessage);

        // Only process valid 5 letter guesses
        if (cleanMessage.Length == 5 )
        {
            wordleManager.ReceiveViewerGuess(cleanMessage, uniqueID);
        }
    }

    // ------------------------------------------------------
    // CLEAN STRING TO LETTERS ONLY (WORDLE-SAFE)
    // ------------------------------------------------------
    private string FilterToLetters(string input)
    {
        System.Text.StringBuilder sb = new System.Text.StringBuilder();

        foreach (char c in input)
        {
            if (char.IsLetter(c))
                sb.Append(c);
        }

        return sb.ToString();
    }

    // ------------------------------------------------------
    // DISPLAY CHAT MESSAGE + LOAD PROFILE IMAGE
    // ------------------------------------------------------
    private void DisplayChatComment(Chat comment, string uniqueID)
    {
        GameObject instance = Instantiate(rowPrefab);
        UIImg profileImgComponent = instance.GetComponentInChildren<UIImg>();
        TMP_Text txt = instance.GetComponentInChildren<TMP_Text>();
        txt.text = $"{comment.Sender.UniqueId}: {comment.Message}";

        instance.transform.SetParent(scrComment.content, false);
        instance.transform.localScale = Vector3.one;
        instance.SetActive(true);

        Destroy(instance, timeToLive);

        // ✔ Check cache first
        if (ProfileImageCache.TryGetSprite(uniqueID, out Sprite cached))
        {
            profileImgComponent.sprite = cached;
            return;
        }

        // ✔ Request only once
        RequestImage(profileImgComponent, comment.Sender.AvatarThumbnail, uniqueID);
    }

    private void RequestImage(UIImg img, TikTokPic picture, string userId)
    {
        if (img == null || picture == null) return;

        mgr.RequestSprite(picture, spr =>
        {
            if (spr != null)
            {
                // assign to the EXACT tile’s image
                img.sprite = spr;
                img.preserveAspect = true;

                // store in cache for next tiles
                ProfileImageCache.Store(userId, spr);
            }
            else
            {
                Debug.Log($"Failed to load profile image for {userId}");
            }
        });
    }


    // ------------------------------------------------------
    // CONNECT / DISCONNECT BUTTON
    // ------------------------------------------------------
    private void OnClick_Connect()
    {
        if (mgr.Connected || mgr.Connecting)
        {
            mgr.DisconnectFromLivestreamAsync();
        }
        else
        {
            if (!string.IsNullOrEmpty(ifRoomId.text))
                mgr.ConnectToRoomAsync(ifRoomId.text, Debug.LogException);
            else
                mgr.ConnectToStreamAsync(ifHostId.text, Debug.LogException);
        }

        UpdateStatus();
        Invoke(nameof(UpdateStatus), 1.5f);
    }

    private void ConnectStatusChange(TikTokLiveClient sender, bool e) => UpdateStatus();

    private void UpdateStatus()
    {
        bool connected = mgr.Connected;
        bool connecting = mgr.Connecting;

        txtStatusPanel.text = connected
            ? "Connected to:"
            : connecting ? "Connecting to:" : "Connect to:";

        txtStatusHostId.gameObject.SetActive(connecting || connected);

        if (connected || connecting)
            txtStatusHostId.text = string.IsNullOrWhiteSpace(mgr.HostName)
                ? mgr.RoomId
                : mgr.HostName;

        bool showInputs = !connected && !connecting;
        ifHostId.gameObject.SetActive(showInputs);
        ifRoomId.gameObject.SetActive(showInputs);

        btnConnect.GetComponentInChildren<TMP_Text>().text =
            connected ? "Disconnect" :
            connecting ? "Cancel" :
            "Connect";
    }
}
