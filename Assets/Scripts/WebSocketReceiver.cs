using UnityEngine;
using System;
using System.Net;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

public class WebSocketReceiver : MonoBehaviour
{
    public SudokuManager sudoku;
    HttpListener http;
    CancellationTokenSource cancelSource;

    void Start()
    {
        cancelSource = new CancellationTokenSource();

        http = new HttpListener();
        http.Prefixes.Add("http://*:21213/ws/");   // TikFinity connects here
        http.Start();

        Debug.Log("WebSocket server started on ws://localhost:21213/ws/");

        Task.Run(() => AcceptLoop(cancelSource.Token));
    }

    async Task AcceptLoop(CancellationToken token)
    {
        while (!token.IsCancellationRequested)
        {
            var ctx = await http.GetContextAsync();

            if (ctx.Request.IsWebSocketRequest)
            {
                Debug.Log("a");
                var wsCtx = await ctx.AcceptWebSocketAsync(null);
                _ = Task.Run(() => HandleClient(wsCtx.WebSocket));
            }
            else
            {
                Debug.Log("closed non-websocket request");
                ctx.Response.StatusCode = 400;
                ctx.Response.Close();
            }
        }
    }

    async Task HandleClient(WebSocket socket)
    {
        byte[] buffer = new byte[1024];

        while (socket.State == WebSocketState.Open)
        {
            var result = await socket.ReceiveAsync(buffer, CancellationToken.None);
            string json = Encoding.UTF8.GetString(buffer, 0, result.Count);

            ChatData data = JsonUtility.FromJson<ChatData>(json);
            sudoku.ProcessInput(data.username, data.comment);
        }
    }

    void OnApplicationQuit()
    {
        cancelSource.Cancel();
        http.Stop();
    }

    [Serializable]
    public class ChatData
    {
        public string username;
        public string comment;
    }
}
