from TikTokLive import TikTokLiveClient
from TikTokLive.events import CommentEvent, ConnectEvent
import socket
import json

client = TikTokLiveClient(unique_id="rhazashi")

# UDP connection (Unity listener)
UDP_IP = "127.0.0.1"
UDP_PORT = 5005
sock = socket.socket(socket.AF_INET, socket.SOCK_DGRAM)


@client.on(ConnectEvent)
async def on_connect(event):
    print(">>> CONNECTED!")


@client.on(CommentEvent)
async def on_comment(event):
    data = {
        "username": event.user.nickname,
        "comment": event.comment
    }

    image_bytes = bytes = await client.web.fetch_image_data(image_url=event.user.avatar_url)
    with open(f"{event.user.unique_id}_avatar.jpg", "wb") as img_file:
        img_file.write(image_bytes)

    json_data = json.dumps(data).encode("utf-8")
    sock.sendto(json_data, (UDP_IP, UDP_PORT))

    print("Sent:", data)

if __name__ == "__main__":
    client.run()
# Replace 'your_tiktok_username' with the actual TikTok username you want to monitor.
