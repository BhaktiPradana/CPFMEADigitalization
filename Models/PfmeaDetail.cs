using System;

namespace CpPfmeaDigitalization.Models
{
    public class PfmeaDetail
    {
        public int Id { get; set; }
        public int PfmeaHeaderId { get; set; }
        public int IssueNo { get; set; }
        public string HistoryChangeAuth { get; set; } = "00";
        public string ProcessItem { get; set; }
        public string ProcessStepStation { get; set; }
        public string ProcessWorkElement { get; set; }
        public string FunctionProcessItem { get; set; }
        public string FunctionProcessStep { get; set; }
        public string FunctionWorkElement { get; set; }
        public string FailureEffect { get; set; }
        public int? Severity { get; set; }
        public string FailureMode { get; set; }
        public string FailureCause { get; set; }
        public string CurrentPreventionControl { get; set; }
        public int? Occurrence { get; set; }
        public string CurrentDetectionControl { get; set; }
        public int? Detection { get; set; }
        public string PfmeaAP_Current { get; set; }
        public string SpProdChar { get; set; }
        public string FilterCode { get; set; }
        public string PreventionAction { get; set; }
        public string DetectionAction { get; set; }
        public string ResponsiblePerson { get; set; }
        public DateTime? TargetCompletionDate { get; set; }
        public string Status { get; set; }
        public string ActionTaken { get; set; }
        public DateTime? CompletionDate { get; set; }
        public int? Severity_New { get; set; }
        public int? Occurrence_New { get; set; }
        public int? Detection_New { get; set; }
        public string SpProdChar_New { get; set; }
        public string PfmeaAP_New { get; set; }

        public string Remarks { get; set; }
    }
}
