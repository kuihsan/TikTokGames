from TikTokLive import TikTokLiveClient
from TikTokLive.events import CommentEvent, ConnectEvent

client = TikTokLiveClient(unique_id="kuih.san")


@client.on(ConnectEvent)
async def on_connect(event):
    print(">>> CONNECTED!")


@client.on(CommentEvent)
async def on_comment(event):
    print("CHAT:", event.user.nickname, ":", event.comment)

client.run()
