using DevExpress.LookAndFeel;
using DevExpress.Utils;
using DevExpress.Utils.Menu;
using DevExpress.XtraEditors;
using DevExpress.XtraScheduler;
using GlutenSizTakip.Business.Servisler;
using GlutenSizTakip.Entities.Concrete;
using GlutenSizTakip.Entities.Enums;
using GlutenSizTakip.UI.Formlar;
using GlutenSizTakip.UI.Ortak;

namespace GlutenSizTakip.UI.Moduller;

/// <summary>
/// Kontrol Takvimi ekranı (DevExpress SchedulerControl): doktor, tahlil, diyetisyen randevuları.
/// - Gün / Hafta / Ay / Liste görünümleri, sağda küçük takvim ve yaklaşan randevular.
/// - Boş alana çift tıklama yeni randevu, randevuya çift tıklama düzenleme açar (kendi penceremiz).
/// - Randevu sürüklenip taşınabilir / uzatılabilir; yeni zaman servis üzerinden doğrulanıp kaydedilir.
/// Takvimin kendi veri deposu bağlı değildir (unbound): randevular servisten okunup takvime aktarılır.
/// </summary>
public class TakvimModul : ModulBase, ICrudModul
{
    private readonly RandevuServisi _servis = new();
    private readonly SchedulerControl _takvim = new();
    private readonly SchedulerDataStorage _depo = new();
    private readonly DateNavigator _kucukTakvim = new();
    private readonly ListBoxControl _lstYaklasan = new();
    private readonly LabelControl _lblSonraki = new();

    /// <summary>Takvimdeki her randevu nesnesinin veritabanındaki Id'si.</summary>
    private readonly Dictionary<Appointment, int> _idler = new();
    private bool _yukleniyor;

    public override string Baslik => "Kontrol Takvimi";

    public override string Aciklama => "Doktor, tahlil ve diyetisyen randevularınız";

    public TakvimModul()
    {
        TakvimiHazirla();

        // Üst çubuk: görünüm düğmeleri + sonraki randevu
        var ust = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 44, WrapContents = false, Padding = new Padding(0, 4, 0, 0) };
        ust.Controls.Add(GorunumDugmesi("Gün", SchedulerViewType.Day));
        ust.Controls.Add(GorunumDugmesi("Hafta", SchedulerViewType.FullWeek));
        ust.Controls.Add(GorunumDugmesi("Ay", SchedulerViewType.Month));
        ust.Controls.Add(GorunumDugmesi("Liste", SchedulerViewType.Agenda));
        var btnBugun = new SimpleButton { Text = "Bugün", Width = 80, Margin = new Padding(16, 3, 3, 3) };
        btnBugun.Click += (_, _) => BuguneGit();
        ust.Controls.Add(btnBugun);
        _lblSonraki.Padding = new Padding(16, 8, 0, 0);
        _lblSonraki.AutoSizeMode = LabelAutoSizeMode.Horizontal;
        _lblSonraki.Appearance.Font = new Font(AppearanceObject.DefaultFont.FontFamily, 10f, FontStyle.Bold);
        ust.Controls.Add(_lblSonraki);

        // Sağ panel: küçük takvim + yaklaşan randevular
        var sag = new PanelControl { Dock = DockStyle.Right, Width = 310, BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder, Padding = new Padding(8, 0, 0, 0) };
        _kucukTakvim.SchedulerControl = _takvim;
        _kucukTakvim.Dock = DockStyle.Top;
        _kucukTakvim.ShowTodayButton = false;   // üstte Türkçe "Bugün" düğmesi var
        _kucukTakvim.ShowWeekNumbers = false;
        _kucukTakvim.Height = 290;   // 6 haftalık aylar da sığsın
        var lblYaklasan = new LabelControl
        {
            Text = "Yaklaşan randevular",
            Dock = DockStyle.Top,
            Padding = new Padding(0, 10, 0, 4),
            AutoSizeMode = LabelAutoSizeMode.Vertical
        };
        lblYaklasan.Appearance.Font = new Font(AppearanceObject.DefaultFont.FontFamily, 10f, FontStyle.Bold);
        _lstYaklasan.Dock = DockStyle.Fill;
        _lstYaklasan.ItemAutoHeight = true;
        _lstYaklasan.Appearance.TextOptions.WordWrap = WordWrap.Wrap;
        _lstYaklasan.DoubleClick += (_, _) =>
        {
            if (_lstYaklasan.SelectedItem is YaklasanOge o)
                _takvim.Start = o.Randevu.Baslangic.Date;   // takvimi o güne götür
        };
        sag.Controls.Add(_lstYaklasan);
        sag.Controls.Add(lblYaklasan);
        sag.Controls.Add(_kucukTakvim);

        Controls.Add(_takvim);
        Controls.Add(sag);
        Controls.Add(ust);
    }

    /// <summary>Yaklaşan listesinde bir satır.</summary>
    private sealed record YaklasanOge(Randevu Randevu)
    {
        public override string ToString() =>
            $"{Randevu.Baslangic:dd.MM.yyyy HH:mm} ({RandevuServisi.GoreceliGun(Randevu.Baslangic)})\n{Randevu.Tur.Metin()}: {Randevu.Baslik}";
    }

    private SimpleButton GorunumDugmesi(string metin, SchedulerViewType gorunum)
    {
        var d = new SimpleButton { Text = metin, Width = 70 };
        d.Click += (_, _) => _takvim.ActiveViewType = gorunum;
        return d;
    }

    private void TakvimiHazirla()
    {
        _takvim.Dock = DockStyle.Fill;
        _takvim.DataStorage = _depo;
        _takvim.ActiveViewType = SchedulerViewType.Month;
        _takvim.Start = DateTime.Today;
        _takvim.Views.MonthView.WeekCount = 6;   // ayın tamamı her zaman sığsın
        _takvim.Views.DayView.TopRowTime = TimeSpan.FromHours(8);
        _takvim.Views.FullWeekView.TopRowTime = TimeSpan.FromHours(8);

        // Görünen dönemde randevu yokken çıkan kenar düğmeleri (varsayılanı İngilizce)
        _takvim.OptionsView.NavigationButtons.PrevCaption = "Önceki randevu";
        _takvim.OptionsView.NavigationButtons.NextCaption = "Sonraki randevu";

        // Ekran her açıldığında bugünü göstersin (küçük takvim bağlanınca tarih değişebiliyor).
        Load += (_, _) => BeginInvoke(BuguneGit);

        // Randevu türlerine göre renkler (takvimin kendi etiket listesi yerine).
        var etiketler = _depo.Appointments.Labels;
        etiketler.Clear();
        foreach (RandevuTuru tur in Enum.GetValues<RandevuTuru>())
            etiketler.Add(etiketler.CreateNewLabel((int)tur, tur.Metin(), tur.Metin(), TurRengi(tur)));

        var izin = _takvim.OptionsCustomization;
        izin.AllowAppointmentCopy = UsedAppointmentType.None;
        izin.AllowAppointmentMultiSelect = false;
        izin.AllowInplaceEditor = UsedAppointmentType.None;   // başlık yerinde yazılmasın, pencere açılsın
        izin.AllowAppointmentDelete = UsedAppointmentType.None; // silme bizim onay mesajımızla yapılır

        // Takvimin hazır randevu penceresi yerine kendi penceremiz
        _takvim.EditAppointmentFormShowing += (_, e) =>
        {
            e.Handled = true;
            if (_idler.TryGetValue(e.Appointment, out int id))
                Duzenle(id);
            else
                YeniRandevu(e.Appointment.Start, e.Appointment.End);
        };

        // Tamamlanan randevuların başına ✓ koy
        _takvim.InitAppointmentDisplayText += (_, e) =>
        {
            if (_idler.TryGetValue(e.Appointment, out int id) && e.Appointment.CustomFields["Tamamlandi"] is true)
                e.Text = "✓ " + e.Text;
        };

        // Sürükleyerek taşıma / boyutlandırma sonrası kaydet
        _depo.AppointmentsChanged += (_, e) =>
        {
            if (_yukleniyor)
                return;
            foreach (Appointment a in e.Objects.OfType<Appointment>())
                if (_idler.TryGetValue(a, out int id))
                    ZamaniKaydet(id, a.Start, a.End);
        };

        _takvim.PopupMenuShowing += (_, e) => SagTikMenusu(e.Menu);
        _takvim.KeyDown += (_, e) => { if (e.KeyCode == Keys.Delete) SeciliyiSil(); };
    }

    /// <summary>
    /// Bugünü gösterir ve seçer. Ay görünümünde ayın ilk haftasından başlar,
    /// böylece ay içindeki geçmiş randevular da görünür.
    /// </summary>
    private void BuguneGit()
    {
        _takvim.GoToToday();
        if (_takvim.ActiveViewType != SchedulerViewType.Month)
            return;
        DateTime bugun = DateTime.Today;
        _takvim.Start = new DateTime(bugun.Year, bugun.Month, 1);
        _takvim.ActiveView.SetSelection(new TimeInterval(bugun, TimeSpan.FromDays(1)), _takvim.SelectedResource);
    }

    public static Color TurRengi(RandevuTuru tur) => tur switch
    {
        RandevuTuru.DoktorKontrolu => Color.FromArgb(187, 222, 251),   // mavi
        RandevuTuru.Tahlil => Color.FromArgb(255, 224, 178),           // turuncu
        RandevuTuru.Diyetisyen => Color.FromArgb(200, 230, 201),       // yeşil
        RandevuTuru.Endoskopi => Color.FromArgb(248, 187, 208),        // pembe
        _ => Color.FromArgb(224, 224, 224)
    };

    /// <summary>Takvimin İngilizce hazır sağ tık menüsü yerine sade Türkçe menü.</summary>
    private void SagTikMenusu(DXPopupMenu menu)
    {
        menu.Items.Clear();
        if (_takvim.SelectedAppointments.Count > 0 && _idler.TryGetValue(_takvim.SelectedAppointments[0], out int id))
        {
            bool tamam = _takvim.SelectedAppointments[0].CustomFields["Tamamlandi"] is true;
            menu.Items.Add(new DXMenuItem("Düzenle", (_, _) => Duzenle(id)));
            menu.Items.Add(new DXMenuItem(tamam ? "Tamamlanmadı olarak işaretle" : "Tamamlandı olarak işaretle",
                (_, _) => TamamlandiDegistir(id, !tamam)));
            menu.Items.Add(new DXMenuItem("Sil", (_, _) => SeciliyiSil()) { BeginGroup = true });
        }
        else
        {
            TimeInterval aralik = _takvim.SelectedInterval;
            menu.Items.Add(new DXMenuItem("Yeni randevu", (_, _) => YeniRandevu(aralik.Start, aralik.End)));
        }
    }

    public override void Yenile()
    {
        try
        {
            List<Randevu> randevular = _servis.Listele();

            _yukleniyor = true;
            _takvim.BeginUpdate();
            try
            {
                _depo.Appointments.Clear();
                _idler.Clear();
                foreach (Randevu r in randevular)
                {
                    Appointment a = _depo.CreateAppointment(AppointmentType.Normal);
                    a.Start = r.Baslangic;
                    a.End = r.Bitis;
                    a.Subject = r.Baslik;
                    a.Location = r.Yer ?? "";
                    a.Description = string.Join("\n", new[] { r.Doktor, r.Not }.Where(x => x != null));
                    a.LabelKey = (int)r.Tur;
                    a.CustomFields["Tamamlandi"] = r.Tamamlandi;
                    _depo.Appointments.Add(a);
                    _idler[a] = r.Id;
                }
            }
            finally
            {
                _takvim.EndUpdate();
                _yukleniyor = false;
            }

            List<Randevu> yaklasan = _servis.Yaklasanlar(6);
            _lstYaklasan.Items.Clear();
            foreach (Randevu r in yaklasan)
                _lstYaklasan.Items.Add(new YaklasanOge(r));
            if (yaklasan.Count == 0)
                _lstYaklasan.Items.Add("Planlanmış randevu yok.");

            Randevu? sonraki = yaklasan.FirstOrDefault();
            _lblSonraki.Text = sonraki == null
                ? "Planlanmış randevu yok · eklemek için takvimde bir güne çift tıklayın"
                : $"Sonraki: {sonraki.Baslangic:dd.MM HH:mm} – {sonraki.Baslik} ({RandevuServisi.GoreceliGun(sonraki.Baslangic)})";
            _lblSonraki.Appearance.ForeColor = sonraki != null && (sonraki.Baslangic.Date - DateTime.Today).Days <= 2
                ? DXSkinColors.ForeColors.Warning
                : DXSkinColors.ForeColors.ControlText;
        }
        catch (Exception ex)
        {
            Mesaj.Hata(ex);
        }
    }

    private void ZamaniKaydet(int id, DateTime bas, DateTime bit)
    {
        try
        {
            _servis.ZamaniDegistir(id, bas, bit);
            VeriDegistiBildir();
        }
        catch (Exception ex)
        {
            Mesaj.Hata(ex);
        }
        // Başarılıysa yaklaşanlar listesi güncellensin; hatalıysa randevu eski yerine dönsün.
        BeginInvoke(Yenile);
    }

    private void TamamlandiDegistir(int id, bool tamamlandi)
    {
        try
        {
            _servis.TamamlandiOlarakIsaretle(id, tamamlandi);
            Yenile();
            VeriDegistiBildir();
        }
        catch (Exception ex)
        {
            Mesaj.Hata(ex);
        }
    }

    private void YeniRandevu(DateTime? bas, DateTime? bit)
    {
        using var form = new RandevuDuzenleForm(_servis, null, bas, bit);
        if (form.ShowDialog(FindForm()) == DialogResult.OK)
        {
            Yenile();
            VeriDegistiBildir();
        }
    }

    private void Duzenle(int id)
    {
        using var form = new RandevuDuzenleForm(_servis, id);
        if (form.ShowDialog(FindForm()) == DialogResult.OK)
        {
            Yenile();
            VeriDegistiBildir();
        }
    }

    private int? SeciliId() =>
        _takvim.SelectedAppointments.Count > 0 && _idler.TryGetValue(_takvim.SelectedAppointments[0], out int id) ? id : null;

    public void YeniKayit()
    {
        TimeInterval aralik = _takvim.SelectedInterval;
        YeniRandevu(aralik.Start, aralik.End);
    }

    public void SeciliyiDuzenle()
    {
        if (SeciliId() is int id)
            Duzenle(id);
        else
            Mesaj.Uyari("Düzenlemek için takvimden bir randevu seçin.");
    }

    public void SeciliyiSil()
    {
        if (SeciliId() is not int id || _servis.GetirId(id) is not Randevu r)
        {
            Mesaj.Uyari("Silmek için takvimden bir randevu seçin.");
            return;
        }
        if (!Mesaj.Onay($"Bu randevu silinsin mi?\n\n{r.Ozet}"))
            return;
        try
        {
            _servis.Sil(id);
            Yenile();
            VeriDegistiBildir();
        }
        catch (Exception ex)
        {
            Mesaj.Hata(ex);
        }
    }
}
