using System.Runtime.Serialization;

namespace HHS.Geocoding
{
    [DataContract]
    public class _summary
    {
        [DataMember(Name = "query", EmitDefaultValue = false)]
        public string query { get; set; }

        [DataMember(Name = "queryType", EmitDefaultValue = false)]
        public string queryType { get; set; }

        [DataMember(Name = "queryTime", EmitDefaultValue = false)]
        public int queryTime { get; set; }

        [DataMember(Name = "numResults", EmitDefaultValue = false)]
        public int numResults { get; set; }

        [DataMember(Name = "offset", EmitDefaultValue = false)]
        public int offset { get; set; }

        [DataMember(Name = "totalResults", EmitDefaultValue = false)]
        public int totalResults { get; set; }

        [DataMember(Name = "fuzzyLevel", EmitDefaultValue = false)]
        public int fuzzyLevel { get; set; }
    }

    [DataContract]
    public class _matchConfidence
    {
        [DataMember(Name = "score", EmitDefaultValue = false)]
        public double score { get; set; }
    }

    [DataContract]
    public class _address
    {
        [DataMember(Name = "streetNumber", EmitDefaultValue = false)]
        public string streetNumber { get; set; }

        [DataMember(Name = "streetName", EmitDefaultValue = false)]
        public string streetName { get; set; }

        [DataMember(Name = "municipality", EmitDefaultValue = false)]
        public string municipality { get; set; }

        [DataMember(Name = "countrySecondarySubdivision", EmitDefaultValue = false)]
        public string countrySecondarySubdivision { get; set; }

        [DataMember(Name = "countrySubdivision", EmitDefaultValue = false)]
        public string countrySubdivision { get; set; }

        [DataMember(Name = "countrySubdivisionName", EmitDefaultValue = false)]
        public string countrySubdivisionName { get; set; }

        [DataMember(Name = "countrySubdivisionCode", EmitDefaultValue = false)]
        public string countrySubdivisionCode { get; set; }

        [DataMember(Name = "postalCode", EmitDefaultValue = false)]
        public string postalCode { get; set; }

        [DataMember(Name = "countryCode", EmitDefaultValue = false)]
        public string countryCode { get; set; }

        [DataMember(Name = "country", EmitDefaultValue = false)]
        public string country { get; set; }

        [DataMember(Name = "countryCodeISO3", EmitDefaultValue = false)]
        public string countryCodeISO3 { get; set; }

        [DataMember(Name = "freeformAddress", EmitDefaultValue = false)]
        public string freeformAddress { get; set; }

        [DataMember(Name = "localName", EmitDefaultValue = false)]
        public string localName { get; set; }
    }

    [DataContract]
    public class _position
    {
        [DataMember(Name = "lat", EmitDefaultValue = false)]
        public double lat { get; set; }

        [DataMember(Name = "lon", EmitDefaultValue = false)]
        public double lon { get; set; }
    }

    [DataContract]
    public class _topLeftPoint
    {
        [DataMember(Name = "lat", EmitDefaultValue = false)]
        public double lat { get; set; }

        [DataMember(Name = "lon", EmitDefaultValue = false)]
        public double lon { get; set; }
    }

    [DataContract]
    public class _btmRightPoint
    {
        [DataMember(Name = "lat", EmitDefaultValue = false)]
        public double lat { get; set; }

        [DataMember(Name = "lon", EmitDefaultValue = false)]
        public double lon { get; set; }
    }

    [DataContract]
    public class _viewport
    {
        [DataMember(Name = "topLeftPoint", EmitDefaultValue = false)]
        public _topLeftPoint topLeftPoint { get; set; }

        [DataMember(Name = "btmRightPoint", EmitDefaultValue = false)]
        public _btmRightPoint btmRightPoint { get; set; }
    }

    [DataContract]
    public class _entryPoints
    {
        [DataMember(Name = "type", EmitDefaultValue = false)]
        public string type { get; set; }

        [DataMember(Name = "position", EmitDefaultValue = false)]
        public _position position { get; set; }
    }

    [DataContract]
    public class _results
    {
        [DataMember(Name = "type", EmitDefaultValue = false)]
        public string type { get; set; }

        [DataMember(Name = "id", EmitDefaultValue = false)]
        public string id { get; set; }

        [DataMember(Name = "score", EmitDefaultValue = false)]
        public double score { get; set; }

        [DataMember(Name = "matchConfidence", EmitDefaultValue = false)]
        public _matchConfidence matchConfidence { get; set; }

        [DataMember(Name = "address", EmitDefaultValue = false)]
        public _address address { get; set; }

        [DataMember(Name = "position", EmitDefaultValue = false)]
        public _position position { get; set; }

        [DataMember(Name = "viewport", EmitDefaultValue = false)]
        public _viewport viewport { get; set; }

        [DataMember(Name = "entryPoints", EmitDefaultValue = false)]
        public _entryPoints entryPoints { get; set; }
    }

    [DataContract]
    public class AzureMapResponse
    {
        [DataMember(Name = "summary", EmitDefaultValue = false)]
        public _summary summary { get; set; }

        [DataMember(Name = "results", EmitDefaultValue = false)]
        public _results[] results { get; set; }
    }
}
