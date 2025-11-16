// TikTokReceiver.cs
using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using UnityEngine;

public class TikTokReceiver : MonoBehaviour
{
    public int listenPort = 5005;
    UdpClient client;
    public AsudokuiInput inputManager;

    void Start()
    {
        client = new UdpClient(listenPort);
        client.BeginReceive(OnReceive, null);
        Debug.Log($"Listening for UDP on {listenPort}");
    }

    void OnReceive(IAsyncResult ar)
    {
        try
        {
            IPEndPoint ep = new IPEndPoint(IPAddress.Any, listenPort);
            byte[] data = client.EndReceive(ar, ref ep);
            string message = Encoding.UTF8.GetString(data);
            // Forward to input manager
            inputManager.ProcessExternalInput(message);
        }
        catch (Exception e)
        {
            Debug.LogError("UDP receive error: " + e);
        }
        finally
        {
            client.BeginReceive(OnReceive, null);
        }
    }

    void OnDestroy()
    {
        if (client != null) client.Close();
    }
}
