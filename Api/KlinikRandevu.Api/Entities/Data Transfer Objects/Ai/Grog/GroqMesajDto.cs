using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace Entities.Data_Transfer_Objects.Ai.Grog
{
    public class GroqMesajDto                 
    {
        [JsonPropertyName("role")]            
        public string Rol { get; set; }       

        [JsonPropertyName("content")]
        public string Icerik { get; set; }    
    }
}
