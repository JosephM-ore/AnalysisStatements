using FamilyRollup.Web.Diagnostics;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();

var app = builder.Build();

if (args.Contains(
        "--write-rollup-baseline",
        StringComparer.OrdinalIgnoreCase))
{
    await RollupBaselineValidation.WriteAsync();
    return;
}

if (args.Contains(
        "--compare-rollup-baseline",
        StringComparer.OrdinalIgnoreCase))
{
    await RollupBaselineValidation.CompareAsync();
    return;
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
        name: "default",
        pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
