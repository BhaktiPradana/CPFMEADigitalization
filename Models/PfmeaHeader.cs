using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace CpPfmeaDigitalization.Models
{
    public class PfmeaHeader
    {
        public int Id { get; set; }
        [Required] public string CompanyName { get; set; }
        public string EngineeringLocation { get; set; }
        public string CustomerName { get; set; }
        public string ModelYearPlatform { get; set; }
        public string Subject { get; set; }
        [DataType(DataType.Date)] public DateTime PfmeaStartDate { get; set; }
        [DataType(DataType.Date)] public DateTime PfmeaRevisionDate { get; set; }
        public string CrossFunctionTeam { get; set; }
        public string PfmeaIdNo { get; set; }
        public string ProcessResponsibility { get; set; }
        public string ConfidentialityLevel { get; set; }
        public List<PfmeaDetail> Details { get; set; } = new List<PfmeaDetail>();
    }
}
