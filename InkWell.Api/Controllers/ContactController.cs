using InkWell.Api.Services;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;

namespace InkWell.Api.Controllers;

public class ContactDto
{
    [Required] public string Name { get; set; } = "";
    [Required, EmailAddress] public string Email { get; set; } = "";
    [Required, MinLength(10)] public string Message { get; set; } = "";
}

[ApiController, Route("api/contact")]
public class ContactController(IEmailService emailService) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> SendMessage([FromBody] ContactDto request)
    {
        if (!ModelState.IsValid) return BadRequest(new { message = "Please fill all fields correctly." });

        var adminEmail = Environment.GetEnvironmentVariable("CONTACT_EMAIL")
            ?? Environment.GetEnvironmentVariable("ADMIN_EMAIL")
            ?? "admin@inkwell.local";

        try
        {
            await emailService.SendContactMessageAsync(adminEmail, request.Name, request.Email, request.Message);
            return Ok(new { message = "Message sent successfully." });
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Contact form error: {ex.Message}");
            return StatusCode(500, new { message = "Could not send message. Try again later." });
        }
    }
}