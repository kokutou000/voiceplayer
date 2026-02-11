using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace vp2
{
    class VoicePreset
    {
        public string Text { get; set; } = string.Empty;
        public float Pitch { get; set; }
        public float Rate { get; set; }
        public string VoiceId { get; set; } = string.Empty;
    }
}
