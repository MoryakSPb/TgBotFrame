using System.Collections.ObjectModel;
using System.Text;
using MessagePack;

namespace TgBotFrame.Transmitter.Shared;

[UnionTag(typeof(HttpPackedMessageRequest), 1)]
[UnionTag(typeof(HttpPackedMessageResponse), 2)]
[MessagePackObject]
public abstract record HttpPackedMessage
{
    [Key(0)]
    public IReadOnlyDictionary<string, IReadOnlyCollection<string>> Headers { get; init; } =
        ReadOnlyDictionary<string, IReadOnlyCollection<string>>.Empty;

    [Key(1)]
    public int ContentLength { get; init; } = 0;

    [Key(2)]
    public byte[] Content { get; init; } = [];

    [IgnoreMember]
    public string ContentString => Encoding.UTF8.GetString(Content);
}