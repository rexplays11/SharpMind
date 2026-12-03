using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using SharpMind.Data;
using SharpMind.Models;
using System;
using System.Collections.Generic;
using System.Linq;

namespace SharpMindApi.Controllers
{
    [Authorize(Roles = "Admin, Profesor")]
    public class OdgovoriController : Controller
    {
        private readonly SharpMindContext _context;

        public OdgovoriController(SharpMindContext context) => _context = context;

        private Korisnik GetTrenutniKorisnik()
        {
            return _context.Korisnici
                .Include(k => k.Uloga)
                .FirstOrDefault(k => k.KorisnikIme == User.Identity.Name);
        }

        private bool MozeDaMenjaPitanje(int pitanjeId)
        {
            var trenutniKorisnik = GetTrenutniKorisnik();
            if (trenutniKorisnik == null) return false;
            if (trenutniKorisnik.Uloga?.UlogaNaziv == "Admin") return true;

            var pitanje = _context.Pitanja.AsNoTracking().FirstOrDefault(p => p.PitanjeId == pitanjeId);
            return pitanje != null && pitanje.KorisnikId == trenutniKorisnik.KorisnikId;
        }

        // INDEX METODA (Prikaz i upravljanje listom)

        // GET: /Odgovori
        [Authorize(Roles = "Admin")]
        public IActionResult Index(string sortOrder, int page = 1, int pageSize = 25)
        {
            try
            {
                if (pageSize < 1) pageSize = 25;

                var trenutniKorisnik = GetTrenutniKorisnik();
                ViewBag.TrenutniKorisnikId = trenutniKorisnik?.KorisnikId;
                ViewBag.IsAdmin = trenutniKorisnik?.Uloga?.UlogaNaziv == "Admin";

                ViewBag.IdSortParm = sortOrder == "id_asc" ? "id_desc" : "id_asc";
                ViewBag.CurrentSort = sortOrder;
                ViewBag.CurrentPageSize = pageSize;

                var query = _context.Odgovori
                    .Include(o => o.Pitanje)
                    .AsQueryable();

                switch (sortOrder)
                {
                    case "id_asc":
                        query = query.OrderBy(o => o.OdgovorId);
                        break;
                    default:
                        query = query.OrderByDescending(o => o.OdgovorId);
                        break;
                }

                var totalItems = query.Count();
                var totalPages = (int)Math.Ceiling(totalItems / (double)pageSize);

                if (page < 1) page = 1;
                if (page > totalPages && totalPages > 0) page = totalPages;

                ViewBag.CurrentPage = page;
                ViewBag.TotalPages = totalPages;
                ViewBag.TotalItems = totalItems;

                var odgovori = query.Skip((page - 1) * pageSize).Take(pageSize).ToList();
                return View(odgovori);
            }
            catch (Exception)
            {
                ViewBag.Error = "Sistemska greška pri učitavanju odgovora.";
                return View(new List<Odgovor>());
            }
        }

        // CREATE METODE (Kreiranje novog odgovora)

        // GET: /Odgovori/Create
        [Authorize(Roles = "Admin")]
        public IActionResult Create(int? pitanjeId)
        {
            if (pitanjeId.HasValue && !MozeDaMenjaPitanje(pitanjeId.Value))
            {
                return Forbid();
            }

            PopuniListe();

            if (pitanjeId.HasValue)
            {
                var model = new Odgovor { PitanjeId = pitanjeId.Value };
                return View(model);
            }

            return View();
        }

        // POST: /Odgovori/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public IActionResult Create(Odgovor odgovor)
        {
            ModelState.Remove("Pitanje");

            if (!MozeDaMenjaPitanje(odgovor.PitanjeId))
            {
                return Forbid();
            }

            if (odgovor.OdgovorTekst != null)
            {
                odgovor.OdgovorTekst = odgovor.OdgovorTekst.Trim();
            }

            var duplikat = _context.Odgovori.Any(o => o.PitanjeId == odgovor.PitanjeId && o.OdgovorTekst.Trim() == odgovor.OdgovorTekst);
            if (duplikat)
            {
                ModelState.AddModelError("OdgovorTekst", "Ovaj odgovor već postoji za izabrano pitanje.");
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Odgovori.Add(odgovor);
                    _context.SaveChanges();
                    return RedirectToAction(nameof(Index));
                }
                catch (Exception)
                {
                    ModelState.AddModelError("", "Greška prilikom upisa odgovora u bazu podataka.");
                }
            }

            PopuniListe();
            return View(odgovor);
        }

        // EDIT METODE (Izmena postojećeg odgovora)

        // GET: /Odgovori/Edit/5
        [Authorize(Roles = "Admin")]
        public IActionResult Edit(int id)
        {
            try
            {
                var odgovor = _context.Odgovori.Find(id);
                if (odgovor == null) return NotFound();

                if (!MozeDaMenjaPitanje(odgovor.PitanjeId))
                {
                    return Forbid();
                }

                PopuniListe();
                return View(odgovor);
            }
            catch (Exception)
            {
                TempData["Error"] = "Sistem ne može da učita formu za izmenu odgovora.";
                return RedirectToAction(nameof(Index));
            }
        }

        // POST: /Odgovori/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public IActionResult Edit(Odgovor odgovor)
        {
            ModelState.Remove("Pitanje");

            var postojeci = _context.Odgovori.Find(odgovor.OdgovorId);
            if (postojeci == null) return NotFound();

            if (!MozeDaMenjaPitanje(postojeci.PitanjeId) || !MozeDaMenjaPitanje(odgovor.PitanjeId))
            {
                return Forbid();
            }

            if (odgovor.OdgovorTekst != null)
            {
                odgovor.OdgovorTekst = odgovor.OdgovorTekst.Trim();
            }

            var duplikat = _context.Odgovori.Any(o => o.PitanjeId == odgovor.PitanjeId && o.OdgovorTekst.Trim() == odgovor.OdgovorTekst && o.OdgovorId != odgovor.OdgovorId);
            if (duplikat)
            {
                ModelState.AddModelError("OdgovorTekst", "Identifikovan je duplikat! Ovaj tekst odgovora već postoji za izabrano pitanje.");
            }

            if (ModelState.IsValid)
            {
                try
                {
                    postojeci.OdgovorTekst = odgovor.OdgovorTekst;
                    postojeci.OdgovorTacnost = odgovor.OdgovorTacnost;
                    postojeci.PitanjeId = odgovor.PitanjeId;

                    _context.SaveChanges();
                    return RedirectToAction(nameof(Index));
                }
                catch (DbUpdateConcurrencyException)
                {
                    ModelState.AddModelError("", "Podaci su u međuvremenu izmenjeni od strane drugog korisnika.");
                }
                catch (Exception)
                {
                    ModelState.AddModelError("", "Sistemska greška pri ažuriranju odgovora.");
                }
            }

            PopuniListe();
            return View(odgovor);
        }

        // GET: /Odgovori/Details/5
        [Authorize(Roles = "Admin")]
        public IActionResult Details(int id)
        {
            try
            {
                var odgovor = _context.Odgovori
                    .Include(o => o.Pitanje)
                    .FirstOrDefault(m => m.OdgovorId == id);

                if (odgovor == null) return NotFound();

                var trenutniKorisnik = GetTrenutniKorisnik();
                ViewBag.TrenutniKorisnikId = trenutniKorisnik?.KorisnikId;
                ViewBag.IsAdmin = trenutniKorisnik?.Uloga?.UlogaNaziv == "Admin";

                return View(odgovor);
            }
            catch (Exception)
            {
                TempData["Error"] = "Greška pri učitavanju detalja odgovora.";
                return RedirectToAction(nameof(Index));
            }
        }

        // POST: /Odgovori/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public IActionResult Delete(int id)
        {
            try
            {
                var o = _context.Odgovori.Find(id);
                if (o == null) return NotFound();

                if (!MozeDaMenjaPitanje(o.PitanjeId))
                {
                    return Forbid();
                }

                _context.Odgovori.Remove(o);
                _context.SaveChanges();
            }
            catch (DbUpdateException)
            {
                TempData["Error"] = "Odgovor ne može biti obrisan jer je povezan sa istorijom polaganja kvizova.";
            }
            catch (Exception)
            {
                TempData["Error"] = "Sistemska greška pri brisanju odgovora.";
            }
            return RedirectToAction(nameof(Index));
        }

        // GET: /Odgovori/Izmena/5
        [Authorize(Roles = "Admin, Profesor")]
        public IActionResult Izmena(int id)
        {
            try
            {
                var odg = _context.Odgovori
                    .Include(o => o.Pitanje)
                    .FirstOrDefault(o => o.OdgovorId == id);

                if (odg == null) return NotFound();

                if (!MozeDaMenjaPitanje(odg.PitanjeId))
                {
                    return Forbid();
                }

                ViewBag.TekstPitanja = odg.Pitanje?.PitanjeTekst ?? "Nepoznato pitanje (Pitanje je obrisano)";

                PopuniListe();
                return View("IzmenaOdgovora", odg);
            }
            catch (Exception ex)
            {
                TempData["Greska"] = "Sistemska greška pri učitavanju (GET Izmena): " + ex.Message;
                return RedirectToAction("Objedinjeno", "Pitanja");
            }
        }

        // POST: /Odgovori/Izmena/5
        [HttpPost]
        [Authorize(Roles = "Admin, Profesor")]
        [ValidateAntiForgeryToken]
        public IActionResult Izmena(Odgovor odg)
        {
            ModelState.Remove("Pitanje");

            var postojeci = _context.Odgovori.Find(odg.OdgovorId);
            if (postojeci == null) return NotFound();

            if (!MozeDaMenjaPitanje(postojeci.PitanjeId))
            {
                return Forbid();
            }

            if (odg.OdgovorTekst != null)
            {
                odg.OdgovorTekst = odg.OdgovorTekst.Trim();
            }

            var duplikat = _context.Odgovori.Any(o => o.PitanjeId == postojeci.PitanjeId && o.OdgovorTekst.Trim() == odg.OdgovorTekst && o.OdgovorId != odg.OdgovorId);
            if (duplikat)
            {
                ModelState.AddModelError("OdgovorTekst", "Ovaj tekst odgovora već postoji za izabrano pitanje.");
            }

            if (ModelState.IsValid)
            {
                try
                {
                    postojeci.OdgovorTekst = odg.OdgovorTekst;
                    postojeci.OdgovorTacnost = odg.OdgovorTacnost;

                    _context.SaveChanges();
                    return RedirectToAction("Objedinjeno", "Pitanja");
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", "Greška pri čuvanju u bazu (POST Izmena): " + ex.Message);
                }
            }

            var pitanje = _context.Pitanja.Find(postojeci.PitanjeId);
            ViewBag.TekstPitanja = pitanje?.PitanjeTekst ?? "Nepoznato pitanje";

            PopuniListe();
            return View("IzmenaOdgovora", odg);
        }

        // GET: /Odgovori/NoviOdgovor
        [Authorize(Roles = "Admin, Profesor")]
        public IActionResult NoviOdgovor(int? pitanjeId)
        {
            try
            {
                if (pitanjeId.HasValue && !MozeDaMenjaPitanje(pitanjeId.Value))
                {
                    return Forbid();
                }

                PopuniListe();
                var model = new Odgovor();

                if (pitanjeId.HasValue)
                {
                    model.PitanjeId = pitanjeId.Value;
                    var pitanje = _context.Pitanja.Find(pitanjeId.Value);
                    ViewBag.TekstPitanja = pitanje?.PitanjeTekst ?? "Nepoznato pitanje";
                }
                else
                {
                    ViewBag.TekstPitanja = "Pitanje nije prosleđeno.";
                }

                return View(model);
            }
            catch (Exception)
            {
                TempData["Greska"] = "Nije moguće otvoriti formu za novi odgovor.";
                return RedirectToAction("Objedinjeno", "Pitanja");
            }
        }

        // POST: /Odgovori/NoviOdgovor
        [HttpPost]
        [Authorize(Roles = "Admin, Profesor")]
        [ValidateAntiForgeryToken]
        public IActionResult NoviOdgovor(Odgovor odgovor)
        {
            ModelState.Remove("Pitanje");

            if (odgovor.PitanjeId <= 0 || !MozeDaMenjaPitanje(odgovor.PitanjeId))
            {
                return Forbid();
            }

            if (odgovor.OdgovorTekst != null)
            {
                odgovor.OdgovorTekst = odgovor.OdgovorTekst.Trim();
            }

            try
            {
                var brojPostojecih = _context.Odgovori.Count(o => o.PitanjeId == odgovor.PitanjeId);
                if (brojPostojecih >= 4)
                {
                    TempData["Greska"] = "Nije moguće dodati odgovor. Pitanje već ima maksimalno 4 odgovora!";
                    return RedirectToAction("Objedinjeno", "Pitanja");
                }

                var duplikat = _context.Odgovori.Any(o => o.PitanjeId == odgovor.PitanjeId && o.OdgovorTekst.Trim() == odgovor.OdgovorTekst);
                if (duplikat)
                {
                    ModelState.AddModelError("OdgovorTekst", "Ovaj tekst odgovora već postoji unutar ovog pitanja.");
                }

                if (ModelState.IsValid)
                {
                    _context.Odgovori.Add(odgovor);
                    _context.SaveChanges();
                    return RedirectToAction("Objedinjeno", "Pitanja");
                }
            }
            catch (Exception)
            {
                ModelState.AddModelError("", "Sistemska greška prilikom validacije ili čuvanja novog odgovora.");
            }

            var ptr = _context.Pitanja.Find(odgovor.PitanjeId);
            ViewBag.TekstPitanja = ptr?.PitanjeTekst ?? "Nepoznato pitanje";

            PopuniListe();
            return View(odgovor);
        }

        // GET: /Odgovori/IzmenaOdgovora/5
        [Authorize(Roles = "Admin, Profesor")]
        public IActionResult IzmenaOdgovora(int id)
        {
            try
            {
                var odgovor = _context.Odgovori.Find(id);
                if (odgovor == null) return NotFound();

                if (!MozeDaMenjaPitanje(odgovor.PitanjeId))
                {
                    return Forbid();
                }

                var pitanje = _context.Pitanja.Find(odgovor.PitanjeId);
                ViewBag.TekstPitanja = pitanje?.PitanjeTekst ?? "Nepoznato pitanje";

                return View(odgovor);
            }
            catch (Exception)
            {
                TempData["Greska"] = "Nije moguće otvoriti odgovor za izmenu.";
                return RedirectToAction("Objedinjeno", "Pitanja");
            }
        }

        // POST: /Odgovori/IzmenaOdgovora
        [HttpPost]
        [Authorize(Roles = "Admin, Profesor")]
        [ValidateAntiForgeryToken]
        public IActionResult IzmenaOdgovora(Odgovor odgovor)
        {
            ModelState.Remove("Pitanje");

            var postojeci = _context.Odgovori.Find(odgovor.OdgovorId);
            if (postojeci == null) return NotFound();

            if (!MozeDaMenjaPitanje(postojeci.PitanjeId))
            {
                return Forbid();
            }

            if (odgovor != null && !string.IsNullOrWhiteSpace(odgovor.OdgovorTekst))
            {
                odgovor.OdgovorTekst = odgovor.OdgovorTekst.Trim();

                bool postoji = _context.Odgovori.Any(o => o.PitanjeId == postojeci.PitanjeId
                                                              && o.OdgovorTekst.ToLower() == odgovor.OdgovorTekst.ToLower()
                                                              && o.OdgovorId != odgovor.OdgovorId);
                if (postoji)
                {
                    ModelState.AddModelError("OdgovorTekst", "Drugi odgovor za ovo pitanje već sadrži ovaj tekst.");
                }
            }

            if (ModelState.IsValid)
            {
                try
                {
                    postojeci.OdgovorTekst = odgovor.OdgovorTekst;
                    postojeci.OdgovorTacnost = odgovor.OdgovorTacnost;

                    _context.SaveChanges();
                    return RedirectToAction("Objedinjeno", "Pitanja");
                }
                catch (DbUpdateConcurrencyException)
                {
                    ModelState.AddModelError("", "Neko je već izmenio ovaj odgovor u bazi podataka.");
                }
                catch (Exception)
                {
                    ModelState.AddModelError("", "Sistemska greška prilikom izmene odgovora.");
                }
            }

            try
            {
                var pitanje = _context.Pitanja.Find(postojeci.PitanjeId);
                ViewBag.TekstPitanja = pitanje?.PitanjeTekst ?? "Nepoznato pitanje";
            }
            catch { }

            return View(odgovor);
        }

        // POST: /Odgovori/ObrisiOdgovor/5
        [HttpPost]
        [Authorize(Roles = "Admin, Profesor")]
        [ValidateAntiForgeryToken]
        public IActionResult ObrisiOdgovor(int id)
        {
            try
            {
                var o = _context.Odgovori.Find(id);
                if (o == null) return NotFound();

                if (!MozeDaMenjaPitanje(o.PitanjeId))
                {
                    return Forbid();
                }

                _context.Odgovori.Remove(o);
                _context.SaveChanges();
            }
            catch (DbUpdateException)
            {
                TempData["Greska"] = "Odgovor ne može biti obrisan jer je povezan sa postojećim rezultatima kvizova.";
            }
            catch (Exception)
            {
                TempData["Greska"] = "Neočekivana greška na bazi podataka prilikom brisanja odgovora.";
            }
            return RedirectToAction("Objedinjeno", "Pitanja");
        }

        private void PopuniListe()
        {
            var trenutniKorisnik = GetTrenutniKorisnik();
            bool isAdmin = trenutniKorisnik?.Uloga?.UlogaNaziv == "Admin";

            var pitanjaQuery = _context.Pitanja.AsQueryable();
            if (!isAdmin && trenutniKorisnik != null)
            {
                pitanjaQuery = pitanjaQuery.Where(p => p.KorisnikId == trenutniKorisnik.KorisnikId);
            }

            ViewBag.Pitanja = pitanjaQuery.OrderBy(p => p.PitanjeTekst).ToList();
        }
    }
}