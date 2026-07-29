using System.Diagnostics;
using System.Text;
using FamilyRollup.Web.Interfaces;
using FamilyRollup.Web.Models;
using FamilyRollup.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace FamilyRollup.Web.Controllers;

public sealed class HomeController : Controller
{
    private const string AnalysisSessionKey =
        "FamilyRollup.AnalysisId";

    private readonly IAnalysisWorkflowService
        _workflowService;

    private readonly IAnalysisResultStore
        _resultStore;

    private readonly IRelationshipStatementPdfService
        _pdfService;

    public HomeController(
        IAnalysisWorkflowService workflowService,
        IAnalysisResultStore resultStore,
        IRelationshipStatementPdfService pdfService)
    {
        _workflowService =
            workflowService;

        _resultStore =
            resultStore;

        _pdfService =
            pdfService;
    }

    [HttpGet("/")]
    public IActionResult Index()
    {
        return View(
            _workflowService.CreateInitialModel());
    }

    [HttpGet("/healthz")]
    public IActionResult Health()
    {
        return Ok(
            new
            {
                status = "ok",
                version =
                    AnalysisWorkflowService.AppVersion
            });
    }

    [HttpPost("/analyze")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Analyze()
    {
        var form =
            await Request.ReadFormAsync();

        var childFiles =
            form.Files.GetFiles("child_pdfs");

        var parentFile =
            form.Files.GetFile("parent_pdf");

        var model =
            await _workflowService
                .AnalyzeUploadsAsync(
                    childFiles,
                    parentFile,
                    form["alias_json"].ToString(),
                    form[
                        "relationship_credit_rate"
                    ].ToString(),
                    form[
                        "relationship_reserve_percent"
                    ].ToString(),
                    form[
                        "relationship_business_name"
                    ].ToString(),
                    form[
                        "relationship_business_address"
                    ].ToString(),
                    form[
                        "relationship_contact_name"
                    ].ToString(),
                    form[
                        "relationship_contact_phone"
                    ].ToString());

        StoreSuccessfulResult(model);

        return View(
            "Index",
            model);
    }

    [HttpPost("/analyze-sample")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AnalyzeSample()
    {
        var form =
            await Request.ReadFormAsync();

        var model =
            await _workflowService
                .AnalyzeSamplesAsync(
                    form[
                        "relationship_business_name"
                    ].ToString(),
                    form[
                        "relationship_business_address"
                    ].ToString(),
                    form[
                        "relationship_contact_name"
                    ].ToString(),
                    form[
                        "relationship_contact_phone"
                    ].ToString());

        StoreSuccessfulResult(model);

        return View(
            "Index",
            model);
    }

    [HttpGet("/download-rollup-csv")]
    public IActionResult DownloadRollupCsv()
    {
        if (!TryGetStoredResult(out var model) ||
            model is null ||
            string.IsNullOrEmpty(model.RollupCsv))
        {
            return RenderMissingAnalysis(
                "Run Build Roll-Up (or Sample Test) " +
                "first, then download the roll-up CSV.");
        }

        var bytes =
            new UTF8Encoding(
                encoderShouldEmitUTF8Identifier: false)
                .GetBytes(model.RollupCsv);

        return File(
            bytes,
            "text/csv; charset=utf-8",
            "family_relationship_rollup.csv");
    }

    [HttpGet("/download-statement-pdf")]
    public IActionResult DownloadStatementPdf()
    {
        if (!TryGetStoredResult(out var model) ||
            model?.Result is null)
        {
            return RenderMissingAnalysis(
                "Run Build Roll-Up (or Sample Test) " +
                "first, then download the statement PDF.");
        }

        var pdfBytes =
            _pdfService.Build(model.Result);

        return File(
            pdfBytes,
            "application/pdf",
            "family_parent_analysis_statement.pdf");
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(
        Duration = 0,
        Location = ResponseCacheLocation.None,
        NoStore = true)]
    public IActionResult Error()
    {
        return View(
            new ErrorViewModel
            {
                RequestId =
                    Activity.Current?.Id ??
                    HttpContext.TraceIdentifier
            });
    }

    private void StoreSuccessfulResult(
        AnalysisPageViewModel model)
    {
        if (model.Result is null ||
            !string.IsNullOrWhiteSpace(model.Error))
        {
            return;
        }

        var previousId =
            HttpContext.Session.GetString(
                AnalysisSessionKey);

        if (!string.IsNullOrWhiteSpace(previousId))
        {
            _resultStore.Remove(previousId);
        }

        var analysisId =
            _resultStore.Store(model);

        HttpContext.Session.SetString(
            AnalysisSessionKey,
            analysisId);
    }

    private bool TryGetStoredResult(
        out AnalysisPageViewModel? model)
    {
        model = null;

        var analysisId =
            HttpContext.Session.GetString(
                AnalysisSessionKey);

        return !string.IsNullOrWhiteSpace(analysisId) &&
               _resultStore.TryGet(
                   analysisId,
                   out model);
    }

    private IActionResult RenderMissingAnalysis(
        string error)
    {
        var model =
            _workflowService.CreateInitialModel();

        model.Error = error;

        return View(
            "Index",
            model);
    }
}
