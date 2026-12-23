using Microsoft.AspNetCore.Mvc;
using FitnessCenter.Web.Models;
using FitnessCenter.Web.Services;

namespace FitnessCenter.Web.Controllers
{
    public class AccountController : Controller
    {
        private readonly UserService _userService;

        public AccountController(UserService userService)
        {
            _userService = userService;
        }

        [HttpGet]
        public IActionResult Login()
        {
            // Eğer kullanıcı zaten giriş yapmışsa, dashboard'a yönlendir
            if (HttpContext.Session.GetString("UserEmail") != null)
            {
                var role = HttpContext.Session.GetString("UserRole");
                return role == "Admin" 
                    ? RedirectToAction("Dashboard", "Admin") 
                    : RedirectToAction("Profile", "Member");
            }
            return View(new LoginViewModel());
        }

        [HttpPost]
        public IActionResult Login(LoginViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var (user, role) = _userService.ValidateLogin(model.Email, model.Password);
            
            if (user == null)
            {
                ModelState.AddModelError("", "E-posta veya şifre hatalı.");
                return View(model);
            }

            if (!user.IsActive)
            {
                ModelState.AddModelError("", "Hesabınız pasif durumda. Lütfen yönetici ile iletişime geçin.");
                return View(model);
            }

            // Session'a kullanıcı bilgilerini kaydet
            HttpContext.Session.SetString("UserEmail", user.Email);
            HttpContext.Session.SetString("UserName", user.Name);
            HttpContext.Session.SetString("UserRole", role);

            // Role göre yönlendirme
            return role == "Admin" 
                ? RedirectToAction("Dashboard", "Admin") 
                : RedirectToAction("Profile", "Member");
        }

        [HttpGet]
        public IActionResult Register()
        {
            // Eğer kullanıcı zaten giriş yapmışsa, dashboard'a yönlendir
            if (HttpContext.Session.GetString("UserEmail") != null)
            {
                return RedirectToAction("Profile", "Member");
            }
            return View(new RegisterViewModel());
        }

        [HttpPost]
        public IActionResult Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            if (_userService.EmailExists(model.Email))
            {
                ModelState.AddModelError("Email", "Bu e-posta adresi zaten kullanılıyor.");
                return View(model);
            }

            if (model.Password != model.ConfirmPassword)
            {
                ModelState.AddModelError("ConfirmPassword", "Şifreler eşleşmiyor.");
                return View(model);
            }

            _userService.RegisterMember(model.Email, model.Password, model.Name);
            
            TempData["SuccessMessage"] = "Kayıt başarılı! Şimdi giriş yapabilirsiniz.";
            return RedirectToAction("Login");
        }

        [HttpGet]
        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Index", "Home");
        }

        [HttpGet]
        public IActionResult AccessDenied()
        {
            return View();
        }
    }
}
