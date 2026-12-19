using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace Entities.Data_Transfer_Objects.Ai.Grog
{
    public class GroqIstekDto                 
    {
        [JsonPropertyName("model")]
        public string Model { get; set; } = "openai/gpt-oss-20b";   

        [JsonPropertyName("messages")]
        public List<GroqMesajDto> Mesajlar { get; set; } = new();
    }
}
