using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Text.Json;

namespace Masterpice;

// Introduces the two people in a meeting room to each other. Sound and video go directly between their browsers.
public sealed class MeetingRooms
{
    private const int MaxMessage = 64 * 1024;
    private readonly ConcurrentDictionary<string, List<Seat>> rooms = new();
    private int calls;

    private sealed class Seat(string user, WebSocket socket)
    {
        private readonly SemaphoreSlim gate = new(1, 1);
        public string User { get; } = user;

        public Task SendAsync(object message) => SendAsync(JsonSerializer.SerializeToUtf8Bytes(message));

        public async Task SendAsync(byte[] message)
        {
            await gate.WaitAsync();
            try
            {
                using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(10));
                if (socket.State == WebSocketState.Open)
                    await socket.SendAsync(message, WebSocketMessageType.Text, true, limit.Token);
            }
            catch (Exception error) when (error is WebSocketException or OperationCanceledException or ObjectDisposedException) { }
            finally { gate.Release(); }
        }

        public void Drop() => socket.Abort();
    }

    public async Task RunAsync(string room, string user, WebSocket socket, CancellationToken cancellation)
    {
        var seat = new Seat(user, socket);
        Seat? replaced = null, other = null;
        var full = false;
        lock (rooms)
        {
            var seats = rooms.GetOrAdd(room, _ => []);
            replaced = seats.Find(row => row.User == user);
            if (replaced != null) seats.Remove(replaced);
            other = seats.FirstOrDefault();
            full = seats.Count >= 2;
            if (!full) seats.Add(seat);
        }
        if (full)
        {
            await seat.SendAsync(new { type = "full" });
            return;
        }
        if (replaced != null)
        {
            // The same person opened the room again, in a new tab or after losing the connection.
            await replaced.SendAsync(new { type = "moved" });
            replaced.Drop();
        }

        try
        {
            if (other != null)
            {
                var call = Interlocked.Increment(ref calls);
                await other.SendAsync(new { type = "ready", call, offer = false });
                await seat.SendAsync(new { type = "ready", call, offer = true });
            }
            while (await ReadAsync(socket, cancellation) is { } message)
            {
                lock (rooms) other = rooms.GetValueOrDefault(room)?.Find(row => row != seat);
                if (other != null) await other.SendAsync(message);
            }
        }
        finally
        {
            other = null;
            lock (rooms)
            {
                if (rooms.TryGetValue(room, out var seats))
                {
                    if (seats.Remove(seat)) other = seats.FirstOrDefault();
                    if (seats.Count == 0) rooms.TryRemove(room, out _);
                }
            }
            if (other != null) await other.SendAsync(new { type = "left" });
        }
    }

    // Null when the connection ended or the message is not acceptable.
    private static async Task<byte[]?> ReadAsync(WebSocket socket, CancellationToken cancellation)
    {
        var buffer = new byte[8 * 1024];
        using var message = new MemoryStream();
        try
        {
            while (true)
            {
                var part = await socket.ReceiveAsync(buffer, cancellation);
                if (part.MessageType != WebSocketMessageType.Text || message.Length + part.Count > MaxMessage) return null;
                message.Write(buffer, 0, part.Count);
                if (part.EndOfMessage) return message.ToArray();
            }
        }
        catch (Exception error) when (error is WebSocketException or OperationCanceledException) { return null; }
    }
}
