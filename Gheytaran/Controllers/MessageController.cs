using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Gheytaran.Data;
using Gheytaran.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Gheytaran.Controllers
{
    [Authorize(Roles = "Admin")]
    public class MessageController : Controller
    {
        private readonly ApplicationDbContext db;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IEmailSender _emailSender;

        public MessageController(ApplicationDbContext db, UserManager<ApplicationUser> userManager, IEmailSender emailSender)
        {
            this.db = db;
            _userManager = userManager;
            _emailSender = emailSender;
        }

        [HttpGet]
        public async Task<IActionResult> ReplyContactUs(int contactId)
        {
            ViewData["userContact"] = await db.ContactUs.FindAsync(contactId);
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> ReplyContactUs(ReplyContactMessageVM replyContactMessage)
        {
            if (!ModelState.IsValid)
            {
                TempData["msg"] = $"عملیات با خطا مواجه شد. جزئیات: لطفا مقادیر فرم را بررسی کنید |danger";
                return View();
            }

            var userContact = await db.ContactUs.FindAsync(replyContactMessage.ContactId);
            var admin = await _userManager.FindByIdAsync(_userManager.GetUserId(User));

            if (userContact != null)
            {
                userContact.AdminId = admin.Id;
                userContact.FullName = admin.Firstname + " " + admin.Lastname;
                userContact.Status = true;
                userContact.AnswerDate = DateTime.Now;
                userContact.Answer = replyContactMessage.ContactAnswer;
                db.ContactUs.Update(userContact);
                try
                {
                    await db.SaveChangesAsync();
                }
                catch (Exception e)
                {
                    TempData["msg"] = $"عملیات با خطا مواجه شد. جزئیات: {e.Message} |danger";
                }
                try
                {
                    await _emailSender.SendEmailAsync(userContact.Email, userContact.Subject, replyContactMessage.ContactAnswer);
                    TempData["msg"] = "ارسال ایمیل موفقیت آمیز بود. |success";
                    return RedirectToAction("Contact", "Admin");
                }
                catch (Exception e)
                {
                    TempData["msg"] = $"عملیات با خطا مواجه شد. جزئیات: {e.Message} |danger";
                }
            }
            else
            {
                return NotFound();
            }

            return RedirectToAction("ReplyContactUs", new { contactId = userContact.Id });
        }
    }
}
