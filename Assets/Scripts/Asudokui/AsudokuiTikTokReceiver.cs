using System.Collections;
using TikTokLiveSharp.Client;
using TikTokLiveSharp.Events;
using TikTokLiveSharp.Events.Objects;
using TikTokLiveUnity;
using TikTokLiveUnity.Utils;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using TikTokPic = TikTokLiveSharp.Events.Objects.Picture;
using UIImg = UnityEngine.UI.Image;
public class AsudokuiTikTokReceiver : MonoBehaviour
{
    public SudokuManager sudokuManager;

    [Header("StatusPanel")]
    [SerializeField] private TMP_Text txtStatusTitle;
    [SerializeField] private TMP_Text txtStatusHostId;
    [SerializeField] private TMP_InputField ifHostId;
    [SerializeField] private TMP_InputField ifRoomId;
    [SerializeField] private Button btnConnect;

    [SerializeField] private GameObject rowPrefab;
    [SerializeField] private float timeToLive = 3f;
    [SerializeField] private ScrollRect scrComment;
    private TikTokLiveManager mgr => TikTokLiveManager.Instance;

    private IEnumerator Start()
    {
        btnConnect.onClick.AddListener(OnClick_Connect);
        mgr.OnConnected += ConnectStatusChange;
        mgr.OnDisconnected += ConnectStatusChange;
        mgr.OnChatMessage += OnComment;
        for (int i = 0; i < 3; i++)
            yield return null; // Wait 3 frames in case Auto-Connect is enabled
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
    private void ConnectStatusChange(TikTokLiveClient sender, bool e) => UpdateStatus();
    private void OnComment(TikTokLiveClient sender, Chat comment)
    {
        if (comment == null || comment.Sender == null)
            return;

        string uniqueID = comment.Sender.UniqueId;
        GameObject instance = Instantiate(rowPrefab);
        Image profileImgComponent = instance.GetComponentInChildren<Image>();
        TMP_Text txt = instance.GetComponentInChildren<TMP_Text>();
        txt.text = $"{comment.Sender.UniqueId} - {comment.Message}";
        instance.transform.SetParent(scrComment.content, false);
        instance.transform.localScale = Vector3.one;
        instance.SetActive(true);
        Destroy(instance, timeToLive);
        if (ProfileImageCache.TryGetSprite(uniqueID, out Sprite cachedSprite))
        {
            profileImgComponent.sprite = cachedSprite;
        }
        else
        {
            RequestImage(profileImgComponent, comment.Sender.AvatarThumbnail, uniqueID);
        }

        sudokuManager?.ProcessInput(comment.Sender.UniqueId, comment.Message);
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

    private void OnClick_Connect()
    {
        bool connected = mgr.Connected;
        bool connecting = mgr.Connecting;

        if (connected || connecting)
            mgr.DisconnectFromLivestreamAsync();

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

    private void UpdateStatus()
    {
        bool connected = mgr.Connected;
        bool connecting = mgr.Connecting;

        txtStatusTitle.text = connected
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
            connected ? "Disconnect"
            : connecting ? "Cancel"
            : "Connect";
    }
}
