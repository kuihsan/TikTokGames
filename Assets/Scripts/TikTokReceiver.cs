using UnityEngine;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

public class TikTokReceiver : MonoBehaviour
{
    private UdpClient listener;
    private Thread receiveThread;
    public int port = 5005;

    public SudokuManager sudokuManager;

    // Simple JSON class for JsonUtility
    [System.Serializable]
    public class ChatPayload
    {
        public string username;
        public string comment;
    }

    void Start()
    {
        listener = new UdpClient(port);
        receiveThread = new Thread(ReceiveData);
        receiveThread.IsBackground = true;
        receiveThread.Start();

        Debug.Log("TikTokReceiver started on port: " + port);
    }

    void ReceiveData()
    {
        IPEndPoint groupEP = new IPEndPoint(IPAddress.Any, port);

        while (true)
        {
            byte[] data = listener.Receive(ref groupEP);
            string json = Encoding.UTF8.GetString(data);

            ChatPayload payload = JsonUtility.FromJson<ChatPayload>(json);

            // ENQUEUE to main thread
            MainThreadDispatcher.Enqueue(() =>
            {
                sudokuManager.ProcessInput(payload.username, payload.comment);
            });
        }
    }


    void OnApplicationQuit()
    {
        listener?.Close();
        receiveThread?.Abort();
    }
}
