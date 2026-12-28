using System.Text.Json.Serialization;

namespace TodoApi.Data;

[JsonConverter(typeof(JsonStringEnumConverter<Priority>))]
public enum Priority
{
    Low = 0,
    Normal = 1,
    High = 2,
}
