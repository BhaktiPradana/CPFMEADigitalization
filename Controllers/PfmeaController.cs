using CpPfmeaDigitalization.Models;
using CpPfmeaDigitalization.Services;
using Dapper;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.Configuration;
using Microsoft.AspNetCore.Authorization;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using ClosedXML.Excel;
using System.IO;

namespace CpPfmeaDigitalization.Controllers
{
    public class PfmeaController : Controller
    {
        private readonly IConfiguration _config;
        private readonly ILogger<PfmeaController> _logger;
        public PfmeaController(IConfiguration config, ILogger<PfmeaController> logger)
        {
            _config = config;
            _logger = logger;
        }
        private IDbConnection Connection => new SqlConnection(_config.GetConnectionString("DefaultConnection"));
        public IActionResult Index()
        {
            try
            {
                using (var db = Connection)
                {
                    _logger.LogInformation("Loading Dashboard PFMEA List");
                    var list = db.Query<PfmeaHeader>("SELECT * FROM PfmeaHeaders ORDER BY CreatedAt DESC").ToList();
                    return View(list);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading Dashboard");
                return View(new List<PfmeaHeader>());
            }
        }
        [Authorize]
        public IActionResult Create()
        {
            return View(new PfmeaHeader());
        }
        [Authorize]
        [HttpPost]
        public IActionResult CreateHeader(PfmeaHeader model)
        {
            try
            {
                if (ModelState.IsValid)
                {
                    using (var db = Connection)
                    {
                        string sql = @"
                            INSERT INTO PfmeaHeaders (CompanyName, EngineeringLocation, CustomerName, ModelYearPlatform, Subject, PfmeaStartDate, PfmeaRevisionDate, CrossFunctionTeam, PfmeaIdNo, ProcessResponsibility, ConfidentialityLevel)
                            VALUES (@CompanyName, @EngineeringLocation, @CustomerName, @ModelYearPlatform, @Subject, @PfmeaStartDate, @PfmeaRevisionDate, @CrossFunctionTeam, @PfmeaIdNo, @ProcessResponsibility, @ConfidentialityLevel);
                            SELECT CAST(SCOPE_IDENTITY() as int)";
                        _logger.LogInformation("Creating new PFMEA Header: {Subject}", model.Subject);
                        int newId = db.QuerySingle<int>(sql, model);
                        _logger.LogInformation("Header created. Redirecting to Edit Worksheet ID: {Id}", newId);
                        return RedirectToAction("Edit", new { id = newId });
                    }
                }
                return View("Create", model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating header");
                return View("Create", model);
            }
        }
        public IActionResult Edit(int id)
        {
            using (var db = Connection)
            {
                var header = db.QuerySingleOrDefault<PfmeaHeader>("SELECT * FROM PfmeaHeaders WHERE Id = @Id", new { Id = id });
                if (header == null) return NotFound();
                var details = db.Query<PfmeaDetail>(@"
            SELECT * FROM PfmeaDetails
            WHERE PfmeaHeaderId = @Id
            ORDER BY IssueNo ASC, Id ASC", new { Id = id }).ToList();

                header.Details = details;

                ViewBag.Guidance = db.Query("SELECT * FROM GuidanceMaster").ToList();
                return View(header);
            }
        }
        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult SaveDetails(PfmeaHeader model)
        {
            using (var db = Connection)
            {
                db.Open();
                using (var transaction = db.BeginTransaction())
                {
                    try
                    {
                        string updateHeaderSql = @"UPDATE PfmeaHeaders SET
                    CompanyName = @CompanyName,
                    EngineeringLocation = @EngineeringLocation,
                    CustomerName = @CustomerName,
                    ModelYearPlatform = @ModelYearPlatform,
                    Subject = @Subject,
                    PfmeaStartDate = @PfmeaStartDate,
                    PfmeaRevisionDate = @PfmeaRevisionDate,
                    CrossFunctionTeam = @CrossFunctionTeam,
                    PfmeaIdNo = @PfmeaIdNo,
                    ProcessResponsibility = @ProcessResponsibility,
                    ConfidentialityLevel = @ConfidentialityLevel
                    WHERE Id = @Id";

                        db.Execute(updateHeaderSql, model, transaction);

                        if (model.Details != null)
                        {
                            foreach (var detail in model.Details)
                            {
                                detail.PfmeaHeaderId = model.Id;
                                if (detail.TargetCompletionDate.HasValue && detail.TargetCompletionDate.Value < new DateTime(1753, 1, 1)) detail.TargetCompletionDate = null;
                                if (detail.CompletionDate.HasValue && detail.CompletionDate.Value < new DateTime(1753, 1, 1)) detail.CompletionDate = null;
                                var resCurrent = PfmeaCalculator.CalculateAP(detail.Severity, detail.Occurrence, detail.Detection);
                                detail.PfmeaAP_Current = resCurrent.AP;
                                detail.FailureEffect = resCurrent.Effect;

                                var resNew = PfmeaCalculator.CalculateAP(detail.Severity_New, detail.Occurrence_New, detail.Detection_New);
                                detail.PfmeaAP_New = resNew.AP;

                                if (detail.Id > 0)
                                {
                                    string updateSql = @"UPDATE PfmeaDetails SET
                                IssueNo=@IssueNo, HistoryChangeAuth=@HistoryChangeAuth, ProcessItem=@ProcessItem,
                                ProcessStepStation=@ProcessStepStation, ProcessWorkElement=@ProcessWorkElement,
                                FunctionProcessItem=@FunctionProcessItem, FunctionProcessStep=@FunctionProcessStep,
                                FunctionWorkElement=@FunctionWorkElement, FailureEffect=@FailureEffect,
                                Severity=@Severity, FailureMode=@FailureMode, FailureCause=@FailureCause,
                                CurrentPreventionControl=@CurrentPreventionControl, Occurrence=@Occurrence,
                                CurrentDetectionControl=@CurrentDetectionControl, Detection=@Detection,
                                PfmeaAP_Current=@PfmeaAP_Current, SpProdChar=@SpProdChar, FilterCode=@FilterCode,
                                PreventionAction=@PreventionAction, DetectionAction=@DetectionAction,
                                ResponsiblePerson=@ResponsiblePerson, TargetCompletionDate=@TargetCompletionDate,
                                Status=@Status, ActionTaken=@ActionTaken, CompletionDate=@CompletionDate,
                                Severity_New=@Severity_New, Occurrence_New=@Occurrence_New, Detection_New=@Detection_New,
                                SpProdChar_New=@SpProdChar_New, PfmeaAP_New=@PfmeaAP_New, Remarks=@Remarks
                                WHERE Id=@Id";

                                    db.Execute(updateSql, detail, transaction);
                                }
                                else
                                {
                                    string insertSql = @"INSERT INTO PfmeaDetails (
                                PfmeaHeaderId, IssueNo, HistoryChangeAuth, ProcessItem, ProcessStepStation, ProcessWorkElement,
                                FunctionProcessItem, FunctionProcessStep, FunctionWorkElement, FailureEffect, Severity,
                                FailureMode, FailureCause, CurrentPreventionControl, Occurrence, CurrentDetectionControl,
                                Detection, PfmeaAP_Current, SpProdChar, FilterCode, PreventionAction, DetectionAction,
                                ResponsiblePerson, TargetCompletionDate, Status, ActionTaken, CompletionDate,
                                Severity_New, Occurrence_New, Detection_New, SpProdChar_New, PfmeaAP_New, Remarks
                            ) VALUES (
                                @PfmeaHeaderId, @IssueNo, @HistoryChangeAuth, @ProcessItem, @ProcessStepStation, @ProcessWorkElement,
                                @FunctionProcessItem, @FunctionProcessStep, @FunctionWorkElement, @FailureEffect, @Severity,
                                @FailureMode, @FailureCause, @CurrentPreventionControl, @Occurrence, @CurrentDetectionControl,
                                @Detection, @PfmeaAP_Current, @SpProdChar, @FilterCode, @PreventionAction, @DetectionAction,
                                @ResponsiblePerson, @TargetCompletionDate, @Status, @ActionTaken, @CompletionDate,
                                @Severity_New, @Occurrence_New, @Detection_New, @SpProdChar_New, @PfmeaAP_New, @Remarks
                            )";

                                    db.Execute(insertSql, detail, transaction);
                                }
                            }
                        }
                        transaction.Commit();
                        TempData["SuccessMessage"] = "Worksheet saved successfully!";
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        TempData["ErrorMessage"] = "Critical Error: " + ex.Message;
                    }
                }
            }
            return RedirectToAction("Edit", new { id = model.Id });
        }
        [HttpGet]
        public IActionResult GetBlankRow(int index, int lastIssueNo)
        {
            try
            {
                var blankDetail = new PfmeaDetail
                {
                    IssueNo = lastIssueNo + 1,
                    Severity = 0,
                    Occurrence = 0,
                    Detection = 0,
                    Severity_New = 0,
                    Occurrence_New = 0,
                    Detection_New = 0
                };
                ViewData["Index"] = index;
                return PartialView("_DetailRow", blankDetail);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating blank row");
                return StatusCode(500, "Internal Server Error");
            }
        }
        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult SaveSingleRow(PfmeaDetail detail)
        {
            try
            {
                using (var db = Connection)
                {
                    if (detail.TargetCompletionDate.HasValue && detail.TargetCompletionDate.Value < new DateTime(1753, 1, 1))
                        detail.TargetCompletionDate = null;
                    if (detail.CompletionDate.HasValue && detail.CompletionDate.Value < new DateTime(1753, 1, 1))
                        detail.CompletionDate = null;
                    var resCurrent = PfmeaCalculator.CalculateAP(detail.Severity, detail.Occurrence, detail.Detection);
                    detail.PfmeaAP_Current = resCurrent.AP;
                    detail.FailureEffect = resCurrent.Effect;
                    var resNew = PfmeaCalculator.CalculateAP(detail.Severity_New, detail.Occurrence_New, detail.Detection_New);
                    detail.PfmeaAP_New = resNew.AP;
                    if (detail.Id > 0)
                    {
                        string updateSql = @"
                    UPDATE PfmeaDetails SET
                        IssueNo=@IssueNo, HistoryChangeAuth=@HistoryChangeAuth, ProcessItem=@ProcessItem,
                        ProcessStepStation=@ProcessStepStation, ProcessWorkElement=@ProcessWorkElement,
                        FunctionProcessItem=@FunctionProcessItem, FunctionProcessStep=@FunctionProcessStep,
                        FunctionWorkElement=@FunctionWorkElement, FailureEffect=@FailureEffect,
                        Severity=@Severity, FailureMode=@FailureMode, FailureCause=@FailureCause,
                        CurrentPreventionControl=@CurrentPreventionControl, Occurrence=@Occurrence,
                        CurrentDetectionControl=@CurrentDetectionControl, Detection=@Detection,
                        PfmeaAP_Current=@PfmeaAP_Current, SpProdChar=@SpProdChar, FilterCode=@FilterCode,
                        PreventionAction=@PreventionAction, DetectionAction=@DetectionAction,
                        ResponsiblePerson=@ResponsiblePerson, TargetCompletionDate=@TargetCompletionDate,
                        Status=@Status, ActionTaken=@ActionTaken, CompletionDate=@CompletionDate,
                        Severity_New=@Severity_New, Occurrence_New=@Occurrence_New, Detection_New=@Detection_New,
                        SpProdChar_New=@SpProdChar_New, PfmeaAP_New=@PfmeaAP_New, Remarks=@Remarks
                    WHERE Id=@Id";

                        db.Execute(updateSql, detail);
                        return Json(new { success = true, message = "Data updated", newId = detail.Id });
                    }
                    else
                    {
                        string insertSql = @"
                    INSERT INTO PfmeaDetails (
                        PfmeaHeaderId, IssueNo, HistoryChangeAuth, ProcessItem, ProcessStepStation, ProcessWorkElement,
                        FunctionProcessItem, FunctionProcessStep, FunctionWorkElement, FailureEffect, Severity,
                        FailureMode, FailureCause, CurrentPreventionControl, Occurrence, CurrentDetectionControl,
                        Detection, PfmeaAP_Current, SpProdChar, FilterCode, PreventionAction, DetectionAction,
                        ResponsiblePerson, TargetCompletionDate, Status, ActionTaken, CompletionDate,
                        Severity_New, Occurrence_New, Detection_New, SpProdChar_New, PfmeaAP_New, Remarks
                    )
                    VALUES (
                        @PfmeaHeaderId, @IssueNo, @HistoryChangeAuth, @ProcessItem, @ProcessStepStation, @ProcessWorkElement,
                        @FunctionProcessItem, @FunctionProcessStep, @FunctionWorkElement, @FailureEffect, @Severity,
                        @FailureMode, @FailureCause, @CurrentPreventionControl, @Occurrence, @CurrentDetectionControl,
                        @Detection, @PfmeaAP_Current, @SpProdChar, @FilterCode, @PreventionAction, @DetectionAction,
                        @ResponsiblePerson, @TargetCompletionDate, @Status, @ActionTaken, @CompletionDate,
                        @Severity_New, @Occurrence_New, @Detection_New, @SpProdChar_New, @PfmeaAP_New, @Remarks
                    );
                    SELECT CAST(SCOPE_IDENTITY() as int)";
                        int newId = db.QuerySingle<int>(insertSql, detail);
                        return Json(new { success = true, message = "New row saved", newId = newId });
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error saving single row");
                return Json(new { success = false, message = ex.Message });
            }
        }
        [HttpGet]
        public IActionResult ExportToExcel(int id)
        {
            try
            {
                using (var db = Connection)
                {
                    var header = db.QuerySingleOrDefault<PfmeaHeader>(
                        "SELECT * FROM PfmeaHeaders WHERE Id = @HeaderId",
                        new { HeaderId = id });

                    if (header == null) return NotFound();

                    var details = db.Query<PfmeaDetail>(@"
                SELECT * FROM PfmeaDetails
                WHERE PfmeaHeaderId = @TargetId
                ORDER BY IssueNo ASC, Id ASC",
                        new { TargetId = id }).ToList();

                    using (var workbook = new XLWorkbook())
                    {
                        var worksheet = workbook.Worksheets.Add("PFMEA Worksheet");
                        worksheet.PageSetup.PaperSize = XLPaperSize.A4Paper;
                        worksheet.PageSetup.PageOrientation = XLPageOrientation.Landscape;
                        worksheet.PageSetup.Margins.SetTop(0.5).SetBottom(0.5).SetLeft(0.5).SetRight(0.5);
                        worksheet.SheetView.FreezeRows(4);
                        worksheet.Cell(1, 1).Value = "PFMEA ID:";
                        worksheet.Cell(1, 2).Value = header.PfmeaIdNo;
                        worksheet.Cell(1, 4).Value = "Model/Year Platform:";
                        worksheet.Cell(1, 5).Value = header.ModelYearPlatform;
                        worksheet.Cell(1, 8).Value = "Subject:";
                        worksheet.Cell(1, 9).Value = header.Subject;
                        worksheet.Range(1, 1, 1, 32).Style.Font.Bold = true;
                        var cellIssue = worksheet.Range(3, 1, 4, 1).Merge();
                        cellIssue.Value = "Issue #";
                        cellIssue.Style.Fill.BackgroundColor = XLColor.White;
                        worksheet.Cell(3, 2).Value = "Continual Improvement";
                        worksheet.Range(3, 3, 3, 5).Merge().Value = "Structure Analysis (Step 2)";
                        worksheet.Range(3, 6, 3, 8).Merge().Value = "Function Analysis (Step 3)";
                        worksheet.Range(3, 9, 3, 12).Merge().Value = "Failure Analysis (Step 4)";
                        worksheet.Range(3, 13, 3, 19).Merge().Value = "Risk Analysis (Step 5)";
                        worksheet.Range(3, 20, 3, 31).Merge().Value = "Optimization (Step 6)";
                        var cellRemarks = worksheet.Range(3, 32, 4, 32).Merge();
                        cellRemarks.Value = "Remarks";
                        cellRemarks.Style.Fill.BackgroundColor = XLColor.White;
                        string[] subHeaders = {
                    "History/ Change Authorization (as applicable)", "1.Process item System, Subsystem, Part Element or Name of process", "2. Process Step Station No. and Name of Focus Element", "3. Process Work Element (Man, Machine, Material (indirect), Miliau (Environtment, etc))",
                    "1. Function of the Process Item\r\nFunction of system, sub-system, Part Element or Process (In-plant, ship to plant, Process Item, Vehicle End User, When known)", "2. Function of the Process Step and Product Characteristic (Quantitative Value is optional)", "3. Function of the Process Work Element and Process Characteristic", "1. Failure Effect (FE)  (In-plant, ship to plant, Process Item, Vehicle End User, When known)",
                    "Severity (S) of FE", "2. Failure Mode (FM) of the Focus Element", "3. Failure Cause (FC) of the Work Element", "Current Prevention Control (PC) of FC", "Occurance (O) of FC", "Current Detection Control (DC) of FC or FM","Detection (D) of FC/FM", "PFMEA AP", "Sp Prod Char", "Filter Code (Optional)", "Prevention Action", "Detection Action", "Responsible Person's Name", "Target Completion Date","Status", "Action Taken with Pointer to Evidence", "Completion Date", "Severity (S)", "Occurrance (O)", "Detection (D)", "Sp Prod Char", "PFMEA AP"
                };

                        for (int i = 0; i < subHeaders.Length; i++)
                        {
                            var cell = worksheet.Cell(4, i + 2);
                            cell.Value = subHeaders[i];
                            if (i == 0) cell.Style.Fill.BackgroundColor = XLColor.Yellow;
                            else if (i == 1 || i == 4 || i == 7) cell.Style.Fill.BackgroundColor = XLColor.LightGray;
                            else if (i == 2 || i == 5 || i == 9 || i == 16 || i == 28)
                            {
                                cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#007bff");
                                cell.Style.Font.FontColor = XLColor.White;
                            }
                            else if (i == 3 || i == 6 || i == 10)
                            {
                                cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#9370db");
                                cell.Style.Font.FontColor = XLColor.White;
                            }
                            else if (i == 8 || i == 11 || i == 12 || i == 13 || i == 14 || i == 15 || i == 18 || i == 19 || i == 25 || i == 26 || i == 27 || i == 29)
                            {
                                cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#28a745");
                                cell.Style.Font.FontColor = XLColor.White;
                            }
                        }
                        var fullHeaderRange = worksheet.Range(3, 1, 4, 32);
                        fullHeaderRange.Style.Font.Bold = true;
                        fullHeaderRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                        fullHeaderRange.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
                        fullHeaderRange.Style.Border.TopBorder = XLBorderStyleValues.Thin;
                        fullHeaderRange.Style.Border.BottomBorder = XLBorderStyleValues.Thin;
                        fullHeaderRange.Style.Border.LeftBorder = XLBorderStyleValues.Thin;
                        fullHeaderRange.Style.Border.RightBorder = XLBorderStyleValues.Thin;
                        int rowIdx = 5;
                        int startDataRow = rowIdx;
                        foreach (var d in details)
                        {
                            worksheet.Cell(rowIdx, 1).Value = d.IssueNo;
                            worksheet.Cell(rowIdx, 2).Value = d.HistoryChangeAuth;
                            worksheet.Cell(rowIdx, 3).Value = d.ProcessItem;
                            worksheet.Cell(rowIdx, 4).Value = d.ProcessStepStation;
                            worksheet.Cell(rowIdx, 5).Value = d.ProcessWorkElement;
                            worksheet.Cell(rowIdx, 6).Value = d.FunctionProcessItem;
                            worksheet.Cell(rowIdx, 7).Value = d.FunctionProcessStep;
                            worksheet.Cell(rowIdx, 8).Value = d.FunctionWorkElement;
                            worksheet.Cell(rowIdx, 9).Value = d.FailureEffect;
                            worksheet.Cell(rowIdx, 10).Value = d.Severity;
                            worksheet.Cell(rowIdx, 11).Value = d.FailureMode;
                            worksheet.Cell(rowIdx, 12).Value = d.FailureCause;
                            worksheet.Cell(rowIdx, 13).Value = d.CurrentPreventionControl;
                            worksheet.Cell(rowIdx, 14).Value = d.Occurrence;
                            worksheet.Cell(rowIdx, 15).Value = d.CurrentDetectionControl;
                            worksheet.Cell(rowIdx, 16).Value = d.Detection;
                            worksheet.Cell(rowIdx, 17).Value = d.PfmeaAP_Current;
                            worksheet.Cell(rowIdx, 18).Value = d.SpProdChar;
                            worksheet.Cell(rowIdx, 19).Value = d.FilterCode;
                            worksheet.Cell(rowIdx, 20).Value = d.PreventionAction;
                            worksheet.Cell(rowIdx, 21).Value = d.DetectionAction;
                            worksheet.Cell(rowIdx, 22).Value = d.ResponsiblePerson;
                            worksheet.Cell(rowIdx, 23).Value = (d.TargetCompletionDate.HasValue) ? d.TargetCompletionDate.Value.ToString("yyyy-MM-dd") : "";
                            worksheet.Cell(rowIdx, 24).Value = d.Status;
                            worksheet.Cell(rowIdx, 25).Value = d.ActionTaken;
                            worksheet.Cell(rowIdx, 26).Value = (d.CompletionDate.HasValue) ? d.CompletionDate.Value.ToString("yyyy-MM-dd") : "";
                            worksheet.Cell(rowIdx, 27).Value = d.Severity_New;
                            worksheet.Cell(rowIdx, 28).Value = d.Occurrence_New;
                            worksheet.Cell(rowIdx, 29).Value = d.Detection_New;
                            worksheet.Cell(rowIdx, 30).Value = d.SpProdChar_New;
                            worksheet.Cell(rowIdx, 31).Value = d.PfmeaAP_New;
                            worksheet.Cell(rowIdx, 32).Value = d.Remarks;
                            var rowRange = worksheet.Range(rowIdx, 1, rowIdx, 32);
                            rowRange.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
                            rowRange.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                            rowRange.Style.Alignment.Vertical = XLAlignmentVerticalValues.Top;

                            rowIdx++;
                        }
                        int lastDataRow = rowIdx - 1;
                        int[] colsToMerge = { 1, 3, 4, 5, 6, 7, 8, 9, 11, 12, 13, 15, 20, 21, 22, 24, 25, 32 };

                        foreach (int col in colsToMerge)
                        {
                            int mergeStart = startDataRow;
                            for (int r = startDataRow + 1; r <= lastDataRow + 1; r++)
                            {
                                string currentVal = (r <= lastDataRow) ? worksheet.Cell(r, col).GetString().Trim() : "UNIQUE_END_VALUE";
                                string prevVal = worksheet.Cell(r - 1, col).GetString().Trim();
                                string currentIssue = (r <= lastDataRow) ? worksheet.Cell(r, 1).GetString().Trim() : "DIFF_ISSUE";
                                string prevIssue = worksheet.Cell(r - 1, 1).GetString().Trim();
                                bool isMatch = (currentIssue == prevIssue);
                                if (isMatch && r <= lastDataRow)
                                {
                                    if (currentVal != prevVal && !string.IsNullOrEmpty(currentVal))
                                    {
                                        isMatch = false;
                                    }
                                }
                                else if (r > lastDataRow)
                                {
                                    isMatch = false;
                                }

                                if (!isMatch)
                                {
                                    if (r - 1 > mergeStart)
                                    {
                                        var range = worksheet.Range(mergeStart, col, r - 1, col);
                                        range.Merge();
                                        range.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
                                        range.Style.Alignment.WrapText = true;
                                        if (col <= 8) range.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                                    }
                                    mergeStart = r;
                                }
                            }
                        }
                        var tableRange = worksheet.Range(startDataRow, 1, lastDataRow, 32);
                        tableRange.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
                        tableRange.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                        worksheet.Columns(1, 32).AdjustToContents();
                        using (var stream = new MemoryStream())
                        {
                            workbook.SaveAs(stream);
                            var content = stream.ToArray();
                            return File(content, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"PFMEA_{header.PfmeaIdNo}_{DateTime.Now:yyyyMMdd}.xlsx");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Export Excel Error");
                return RedirectToAction("Edit", new { id = id });
            }
            return BadRequest("Unable to generate Excel file.");
        }
    }
}
