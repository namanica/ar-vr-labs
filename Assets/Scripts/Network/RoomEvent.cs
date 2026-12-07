using System;

// Типи подій кімнати, які Unity надсилає на сервер (POST /events).
public enum RoomEventType
{
    TrackPlayed,
    BookPicked,
    GuitarPicked,
    TeaDrunk
}

// JSON-пакет однієї події.
[Serializable]
public class RoomEvent
{
    public string type;
    public string item;
    public string timestamp;
}

public static class RoomEventTypeExtensions
{
    // Назви типів у тому вигляді, який очікує сервер (MockServer/constants.js -> EVENT_TYPES).
    public static string ToApiName(this RoomEventType type)
    {
        return type switch
        {
            RoomEventType.TrackPlayed => "track_played",
            RoomEventType.BookPicked => "book_picked",
            RoomEventType.GuitarPicked => "guitar_picked",
            RoomEventType.TeaDrunk => "tea_drunk",
            _ => throw new ArgumentOutOfRangeException(nameof(type), type, null)
        };
    }
}
