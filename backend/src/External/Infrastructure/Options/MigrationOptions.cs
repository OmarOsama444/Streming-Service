using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Infrastructure.Options
{
    public class MigrationOptions
    {
        public bool DatabaseOnStartup { get; set; }
        public bool MinioOnStartup { get; set; }
    }
}