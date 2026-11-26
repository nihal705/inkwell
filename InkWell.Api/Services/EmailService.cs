using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace InkWell.Api.Services;

public interface IEmailService
{
    Task SendOtpEmailAsync(string toEmail, string otpCode, string? templateType = null);
    Task SendContactMessageAsync(string toEmail, string senderName, string senderEmail, string message);
}

public class ResendEmailService(HttpClient http, IConfiguration config) : IEmailService
{
    private const string ResendEndpoint = "https://api.resend.com/emails";
    private const string DefaultFromEmail = "InkWell <noreply@inkwell.gnihal.com>";

    public Task SendOtpEmailAsync(string toEmail, string otpCode, string? templateType = null)
    {
        var isRegister = string.Equals(templateType, "register", StringComparison.OrdinalIgnoreCase);
        var subject = isRegister ? "Verify your InkWell account" : "Reset your InkWell password";
        var safeCode = WebUtility.HtmlEncode(otpCode);
        var html = isRegister ? BuildRegisterOtpHtml(safeCode) : BuildPasswordResetHtml(safeCode);
        return SendViaResendAsync(toEmail, subject, html);
    }

    public Task SendContactMessageAsync(string toEmail, string senderName, string senderEmail, string message)
    {
        var safeName = WebUtility.HtmlEncode(senderName.Trim());
        var safeEmail = WebUtility.HtmlEncode(senderEmail.Trim());
        var safeMessage = WebUtility.HtmlEncode(message.Trim()).Replace("\n", "<br>");
        var html = BuildContactMessageHtml(safeName, safeEmail, safeMessage);
        return SendViaResendAsync(toEmail, $"InkWell Contact: {senderName.Trim()}", html, replyTo: senderEmail.Trim());
    }

    private async Task SendViaResendAsync(string toEmail, string subject, string html, string? replyTo = null)
    {
        var apiKey = Environment.GetEnvironmentVariable("RESEND_API_KEY")
            ?? Environment.GetEnvironmentVariable("RESEND_API")
            ?? config["Resend:ApiKey"];

        if (string.IsNullOrWhiteSpace(apiKey))
            throw new InvalidOperationException("Resend API key (RESEND_API / RESEND_API_KEY) is missing.");

        var fromEmail = Environment.GetEnvironmentVariable("RESEND_FROM_EMAIL")
            ?? config["Resend:FromEmail"];
        if (string.IsNullOrWhiteSpace(fromEmail))
            fromEmail = DefaultFromEmail;

        var payload = new Dictionary<string, object>
        {
            ["from"] = fromEmail,
            ["to"] = new[] { toEmail },
            ["subject"] = subject,
            ["html"] = html
        };
        if (!string.IsNullOrWhiteSpace(replyTo))
            payload["reply_to"] = replyTo;

        using var request = new HttpRequestMessage(HttpMethod.Post, ResendEndpoint);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
        request.Content = JsonContent.Create(payload);

        using var response = await http.SendAsync(request);
        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync();
            throw new Exception($"Resend failed: {response.StatusCode} - {body}");
        }
    }

    private static string BuildRegisterOtpHtml(string safeOtpCode) => $$"""
<!DOCTYPE html>
<html lang="en">
<head>
  <meta charset="utf-8">
  <meta name="viewport" content="width=device-width, initial-scale=1.0">
  <meta http-equiv="X-UA-Compatible" content="IE=edge">
  <title>Verify your InkWell account</title>
  <style type="text/css">
    /* Reset & Client-Specific Styles */
    body, table, td, a { -webkit-text-size-adjust: 100%; -ms-text-size-adjust: 100%; }
    table, td { mso-table-lspace: 0pt; mso-table-rspace: 0pt; }
    img { -ms-interpolation-mode: bicubic; border: 0; outline: none; text-decoration: none; }
    
    /* Mobile Responsive Breakpoints */
    @media screen and (max-width: 600px) {
      .email-wrapper {
        padding: 16px 10px !important;
      }
      .email-container {
        width: 100% !important;
        border-radius: 8px !important;
      }
      .header-cell {
        padding: 24px 22px 18px !important;
      }
      .content-cell {
        padding: 26px 22px 24px !important;
      }
      .footer-cell {
        padding: 18px 22px !important;
      }
      .heading-title {
        font-size: 20px !important;
        line-height: 1.3 !important;
      }
      .otp-box {
        padding: 18px 12px !important;
        margin: 22px 0 !important;
      }
      .otp-number {
        font-size: 28px !important;
        letter-spacing: 6px !important;
        margin-left: 6px !important;
      }
      .body-text {
        font-size: 14px !important;
        line-height: 1.6 !important;
      }
    }
  </style>
</head>
<body style="margin: 0; padding: 0; background-color: #faf7f2; font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, Helvetica, Arial, sans-serif; color: #1b1a17; -webkit-font-smoothing: antialiased;">

  <!-- Outer Canvas Table -->
  <table role="presentation" width="100%" cellspacing="0" cellpadding="0" border="0" class="email-wrapper" style="background-color: #faf7f2; padding: 40px 15px;">
    <tr>
      <td align="center">
        
        <!-- Main Card Container -->
        <table role="presentation" width="100%" cellspacing="0" cellpadding="0" border="0" class="email-container" style="max-width: 560px; background-color: #ffffff; border: 1px solid #e8e3d9; border-radius: 12px; overflow: hidden; box-shadow: 0 4px 14px rgba(0,0,0,0.03);">
          
          <!-- Editorial Header -->
          <tr>
            <td class="header-cell" style="padding: 32px 36px 20px; border-bottom: 1px solid #f1ece4; text-align: left;">
              <div style="font-size: 24px; font-weight: 700; font-family: Georgia, serif; color: #1b1a17; letter-spacing: -0.5px;">
                <span style="color: #c2410c; margin-right: 4px;">✦</span>Ink<span style="color: #c2410c;">Well</span>
              </div>
              <p style="margin: 4px 0 0; font-size: 13px; color: #78716c; text-transform: uppercase; letter-spacing: 0.8px; font-weight: 500;">
                Where readers become writers.
              </p>
            </td>
          </tr>

          <!-- Main Body Content -->
          <tr>
            <td class="content-cell" style="padding: 36px 36px 28px; text-align: left;">
              
              <h1 class="heading-title" style="margin: 0 0 14px; font-size: 22px; font-weight: 700; font-family: Georgia, serif; color: #1b1a17; line-height: 1.35;">
                Verify your email address
              </h1>

              <p class="body-text" style="margin: 0 0 20px; font-size: 15px; line-height: 1.6; color: #44403c;">
                Welcome to InkWell. You're one step away from joining our community of curious readers and considered writers. Please enter this 6-digit verification code to complete your registration:
              </p>

              <!-- Responsive OTP Box -->
              <div class="otp-box" style="background-color: #faf7f2; border: 1.5px dashed #c2410c; border-radius: 8px; padding: 22px; text-align: center; margin: 26px 0;">
                <div style="font-size: 11px; text-transform: uppercase; letter-spacing: 1.5px; color: #78716c; margin-bottom: 8px; font-weight: 600;">
                  Verification Code
                </div>
                <div class="otp-number" style="font-family: 'SF Pro Display', 'Courier New', Courier, monospace; font-size: 36px; font-weight: 700; letter-spacing: 8px; color: #c2410c; margin-left: 8px; display: inline-block;">
                  {{safeOtpCode}}
                </div>
              </div>

              <p style="margin: 0 0 8px; font-size: 13px; color: #78716c; line-height: 1.5;">
                ⏱ <b>Note:</b> This code will expire in <b>10 minutes</b>.
              </p>
              
              <p style="margin: 0 0 24px; font-size: 13px; color: #78716c; line-height: 1.5;">
                If you did not attempt to create an account on InkWell, you can safely ignore this email.
              </p>

              <!-- Publisher Masthead Signoff -->
              <div style="border-top: 1px solid #f1ece4; padding-top: 20px; margin-top: 20px;">
                <p style="margin: 0; font-size: 14px; font-weight: 600; color: #1b1a17;">
                  G Nihal
                </p>
                <p style="margin: 2px 0 0; font-size: 13px; color: #78716c;">
                  Founder &amp; Publisher, InkWell
                </p>
              </div>

            </td>
          </tr>

          <!-- Subtle Footer -->
          <tr>
            <td class="footer-cell" style="background-color: #faf7f2; padding: 20px 36px; border-top: 1px solid #f1ece4; text-align: center;">
              <p style="margin: 0; font-size: 12px; color: #a8a29e; line-height: 1.4;">
                © 2026 InkWell · Made for considered writing.
              </p>
            </td>
          </tr>

        </table>
        
      </td>
    </tr>
  </table>

</body>
</html>
""";

    private static string BuildPasswordResetHtml(string safeOtpCode) => $$"""
<!DOCTYPE html>
<html lang="en">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1.0">
<meta name="x-apple-disable-message-reformatting">
<meta name="format-detection" content="telephone=no,address=no,email=no,date=no">
<title>Reset your InkWell password</title>
<style>
  /* Mobile enhancements — ignored by clients that strip <style> */
  @media only screen and (max-width: 480px) {
    .outer-wrap { padding: 20px 12px !important; }
    .card { border-radius: 12px !important; }
    .header { padding: 18px 20px !important; }
    .brand { font-size: 20px !important; }
    .content { padding: 26px 20px 8px 20px !important; }
    .h1 { font-size: 22px !important; }
    .body-text { font-size: 14px !important; }
    .otp-wrap { padding: 0 20px 20px 20px !important; }
    .otp-box { padding: 16px 20px !important; }
    .otp-code { font-size: 26px !important; letter-spacing: 5px !important; }
    .warning { padding: 0 20px 22px 20px !important; }
    .warning-inner { font-size: 12px !important; padding: 10px 12px !important; }
    .footer { padding: 16px 20px 22px 20px !important; }
    .footer-text { font-size: 11px !important; }
    .copyright { font-size: 10px !important; margin-top: 14px !important; }
  }
  @media only screen and (max-width: 360px) {
    .otp-code { font-size: 22px !important; letter-spacing: 3px !important; }
    .h1 { font-size: 20px !important; }
  }
</style>
</head>
<body style="margin:0;padding:0;background-color:#faf7f2;font-family:-apple-system,BlinkMacSystemFont,'Segoe UI',Arial,sans-serif;color:#1b1a17;-webkit-text-size-adjust:100%;-ms-text-size-adjust:100%;">

  <table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0" class="outer-wrap" style="background-color:#faf7f2;padding:40px 20px;">
    <tr>
      <td align="center">

        <table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0" class="card" style="max-width:560px;width:100%;background:#ffffff;border:1px solid #e7e1d6;border-radius:14px;overflow:hidden;">

          <!-- Header bar -->
          <tr>
            <td class="header" style="background:#c2410c;padding:22px 32px;">
              <span class="brand" style="color:#ffffff;font-family:Georgia,'Times New Roman',serif;font-size:22px;font-weight:700;letter-spacing:-0.5px;line-height:1;">Ink<span style="color:#fde8dc;">Well</span></span>
            </td>
          </tr>

          <!-- Body copy -->
          <tr>
            <td class="content" style="padding:36px 32px 12px 32px;">
              <p style="margin:0 0 10px 0;font-size:12px;font-weight:700;letter-spacing:1.3px;text-transform:uppercase;color:#c2410c;line-height:1.4;">Password reset</p>
              <h1 class="h1" style="margin:0 0 14px 0;font-family:Georgia,'Times New Roman',serif;font-size:26px;line-height:1.25;color:#1b1a17;font-weight:600;">Here's your code</h1>
              <p class="body-text" style="margin:0 0 24px 0;font-size:15px;line-height:1.6;color:#6b655b;">Enter this 6-digit code to reset your InkWell password. It expires in 10 minutes.</p>
            </td>
          </tr>

          <!-- OTP box -->
          <tr>
            <td align="center" class="otp-wrap" style="padding:0 32px 26px 32px;">
              <table role="presentation" cellpadding="0" cellspacing="0" border="0" style="margin:0 auto;">
                <tr>
                  <td align="center" class="otp-box" style="background:#fde8dc;border:1px dashed #c2410c;border-radius:10px;padding:22px 28px;">
                    <div class="otp-code" style="font-family:'Courier New',Courier,monospace;font-size:32px;font-weight:700;letter-spacing:8px;color:#c2410c;line-height:1;white-space:nowrap;mso-line-height-rule:exactly;">{{safeOtpCode}}</div>
                  </td>
                </tr>
              </table>
            </td>
          </tr>

          <!-- Warning -->
          <tr>
            <td class="warning" style="padding:0 32px 30px 32px;">
              <p class="warning-inner" style="margin:0;font-size:13px;line-height:1.6;color:#6b655b;padding:12px 16px;background:#fff8e1;border-radius:8px;border-left:3px solid #d4a72c;">Didn't request this? You can safely ignore this email. Your password won't change until you enter this code.</p>
            </td>
          </tr>
        </table>

        <p class="copyright" style="margin:20px 0 0 0;font-size:11px;color:#a39b8c;text-align:center;line-height:1.4;">© 2026 InkWell · Where readers become writers.</p>

      </td>
    </tr>
  </table>

</body>
</html>
""";

    private static string BuildContactMessageHtml(string safeName, string safeEmail, string safeMessage) => $$"""
<!DOCTYPE html>
<html lang="en">
<head>
  <meta charset="utf-8">
  <title>New Contact Message — InkWell</title>
</head>
<body style="margin:0;padding:32px 16px;background-color:#faf7f2;font-family:-apple-system,BlinkMacSystemFont,'Segoe UI',Roboto,Arial,sans-serif;color:#1b1a17;">
  <table role="presentation" width="100%" cellspacing="0" cellpadding="0" border="0" style="max-width:560px;margin:0 auto;background:#ffffff;border:1px solid #e8e3d9;border-radius:12px;overflow:hidden;">
    <tr>
      <td style="padding:24px 32px;border-bottom:1px solid #f1ece4;">
        <div style="font-size:22px;font-weight:700;font-family:Georgia,serif;color:#1b1a17;">
          <span style="color:#c2410c;margin-right:4px;">✦</span>Ink<span style="color:#c2410c;">Well</span>
        </div>
        <p style="margin:4px 0 0;font-size:12px;color:#78716c;text-transform:uppercase;letter-spacing:0.8px;">New Contact Form Message</p>
      </td>
    </tr>
    <tr>
      <td style="padding:28px 32px;">
        <p style="margin:0 0 8px;font-size:14px;color:#44403c;"><b>From:</b> {{safeName}} ({{safeEmail}})</p>
        <div style="margin-top:16px;padding:16px 18px;background:#faf7f2;border-left:3px solid #c2410c;border-radius:6px;font-size:14px;line-height:1.6;color:#1b1a17;">
          {{safeMessage}}
        </div>
      </td>
    </tr>
  </table>
</body>
</html>
""";
}
