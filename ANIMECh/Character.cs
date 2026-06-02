using System;
using System.Collections.Generic;
using System.Text;

namespace ANIMECh.Models
{
    public class Character
    {
        public required int Id { get; set; }
        public required string Name { get; set; }
        public required string Anime { get; set; }
        public required string Race { get; set; }
        public required int Level { get; set; }
    }
}
