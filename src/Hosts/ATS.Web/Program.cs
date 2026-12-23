using ATS.Web.Components;
using ATS.Web.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// Web KHONG tham chieu project module nao — no goi API qua HTTP.
// Nho vay giao dien khong bao gio doc thang DbContext.
//
// Doc config ra bien local TRUOC: delegate cua AddHttpClient chay lai o MOI lan
// CreateClient, nen de nguyen ben trong thi moi lan goi API deu duyet lai chuoi
// configuration provider va cap phat mot Uri moi. Ngoai ra closure se giu tham
// chieu toi `builder` suot doi tien trinh thay vi chi giu mot Uri.
var apiBaseUri = new Uri(builder.Configuration["ApiBaseUrl"] ?? "http://localhost:8080");

// Timeout 40s > 30s timeout cung cua score-preview (ADR-2): de API tu roi xuong Keyword
// va tra diem, thay vi Web cat ngang truoc.
builder.Services.AddHttpClient("ats-api", client =>
{
    client.BaseAddress = apiBaseUri;
    client.Timeout = TimeSpan.FromSeconds(40);
});

// Moi circuit (mot tab) co phien dang nhap rieng.
builder.Services.AddScoped<AuthSession>();
builder.Services.AddScoped<ApiClient>();
builder.Services.AddScoped<AuthApi>();
builder.Services.AddScoped<CvApi>();
builder.Services.AddScoped<JobApi>();
builder.Services.AddScoped<ApplicationApi>();
builder.Services.AddScoped<InterviewApi>();
builder.Services.AddScoped<AiApi>();
builder.Services.AddScoped<ReportApi>();
builder.Services.AddScoped<AdminApi>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
}

app.UseAntiforgery();

// .NET 10: blazor.web.js va file trong wwwroot duoc phuc vu qua manifest static assets.
// UseStaticFiles cu khong co _framework/blazor.web.js trong ban publish -> trang trong.
app.MapStaticAssets();

// Trinh duyet co the khong toi duoc API (vd trong compose API la http://api:8080) nen Web chuyen tiep anh.
// Khong gan token: chi anh cua tin ai cung xem duoc moi ra qua duong nay.
app.MapGet("/job-images/{id:guid}", async (Guid id, HttpContext context, IHttpClientFactory factory) =>
{
    using var request = new HttpRequestMessage(HttpMethod.Get, $"api/jobs/{id}/image");
    if (context.Request.Headers.IfNoneMatch.Count > 0)
    {
        request.Headers.TryAddWithoutValidation("If-None-Match", context.Request.Headers.IfNoneMatch.ToString());
    }

    HttpResponseMessage response;
    try
    {
        response = await factory.CreateClient("ats-api")
            .SendAsync(request, HttpCompletionOption.ResponseHeadersRead, context.RequestAborted);
    }
    catch (HttpRequestException)
    {
        context.Response.StatusCode = StatusCodes.Status502BadGateway;
        return;
    }

    using (response)
    {
        if (!response.IsSuccessStatusCode && response.StatusCode != System.Net.HttpStatusCode.NotModified)
        {
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            return;
        }

        context.Response.StatusCode = (int)response.StatusCode;
        context.Response.Headers.CacheControl = "private, no-cache";
        context.Response.Headers.XContentTypeOptions = "nosniff";
        context.Response.Headers.ETag = response.Headers.ETag?.ToString();
        if (response.IsSuccessStatusCode)
        {
            context.Response.ContentType = response.Content.Headers.ContentType?.ToString();
            await response.Content.CopyToAsync(context.Response.Body, context.RequestAborted);
        }
    }
});

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
