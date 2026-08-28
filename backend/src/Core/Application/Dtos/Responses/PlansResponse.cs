using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Application.Dtos.Responses
{
    public class GeneratePlansResponse
    {
        public ICollection<PlansResponse> Plans { get; set; } = [];
    }
    public class PlansResponse
    {
        public int Id { get; set; }
        public ICollection<LocationResponse> Locations { get; set; } = [];
    }
    public class LocationResponse
    {
        public Guid Id { get; set; }
        public Guid ZoneId { get; set; }
        public string? ZoneName { get; set; }
        public string Type { get; set; } = null!;
        public string? Name { get; set; }
        public double Latitude { get; set; }
        public double Longitude { get; set; }
        public string? FormattedAddress { get; set; }
    }
}