using System;
using System.Drawing;
using System.Windows.Forms;

namespace UI2.Shell;

/// <summary>
/// Kabuğun ve temalı kontrollerin canlı önizlemesi. Hiçbir ayara yazmaz, hiçbir iş akışını
/// başlatmaz - tek işi her şeyi gerçek fontla ve gerçek DPI'da bir arada göstermek.
///
/// Sayfalardaki kartlar örnek: gerçek entegrasyonda aynı <see cref="ShellWindow.AddPage"/>
/// çağrısına mevcut <c>UI2.ScreenCapture.UserControls</c> kontrolleri verilecek.
///
/// Üretim akışına bağlı değil. Görmek için Form1'in Araçlar menüsüne tek satır eklemek yeterli:
///     new UI2.Shell.ShellPreviewForm().Show();
/// Kabuk gerçekten devreye girdiğinde bu dosya silinir.
/// </summary>
public class ShellPreviewForm : ShellWindow
{
	public ShellPreviewForm()
	{
		VersionText = "v1.3.74";
		ProfileText = "Karakter 1 — Warrior";
		SetLicense("42 gün", ShellTheme.Accent);
		AlwaysOnTop = false;

		AddPage("Ekran Yakalama", BuildCapturePage());
		AddPage("Makro", BuildMacroPage());
		AddPage("Alanlar", BuildAreasPage());
		AddPage("Şablonlar", Placeholder("Şablon Yöneticisi buraya gelecek"));
		AddPage("Durum", BuildStatusPage());
		AddPage("Loglar", Placeholder("Log penceresi buraya gelecek"));
	}

	// ─────────────────────────── sayfa iskeleti ───────────────────────────

	/// <summary>İki eşit sütunlu, kaydırılabilir sayfa - maketin kart ızgarası.</summary>
	private static TableLayoutPanel NewTwoColumnPage(out FlowLayoutPanel left, out FlowLayoutPanel right)
	{
		ShellScrollPanel leftScroll = NewColumn(out left);
		ShellScrollPanel rightScroll = NewColumn(out right);

		TableLayoutPanel page = new TableLayoutPanel
		{
			Dock = DockStyle.Fill,
			ColumnCount = 2,
			RowCount = 1,
			Padding = new Padding(14),
			BackColor = ShellTheme.Window
		};
		page.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
		page.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
		page.Controls.Add(leftScroll, 0, 0);
		page.Controls.Add(rightScroll, 1, 0);
		return page;
	}

	/// <summary>Temalı kaydırıcı + içinde yüksekliğini kendi hesaplayan dikey akış.</summary>
	private static ShellScrollPanel NewColumn(out FlowLayoutPanel flow)
	{
		flow = new FlowLayoutPanel
		{
			FlowDirection = FlowDirection.TopDown,
			WrapContents = false,
			AutoSize = true,
			AutoSizeMode = AutoSizeMode.GrowAndShrink,
			BackColor = ShellTheme.Window,
			Padding = new Padding(0)
		};
		ShellScrollPanel scroll = new ShellScrollPanel { Dock = DockStyle.Fill };
		scroll.SetContent(flow);
		return scroll;
	}

	/// <summary>
	/// Kartı sütuna ekler ve genişliğini sütuna bağlar. FlowLayoutPanel çocuğun genişliğini
	/// kendiliğinden ayarlamaz (TopDown akışında Dock/Anchor işe yaramaz), o yüzden sütun her
	/// boyutlandığında elle set ediliyor; dikey kaydırma çubuğu çıkınca da daralması gerekiyor.
	/// </summary>
	private static void Add(FlowLayoutPanel column, ShellCard card)
	{
		card.Margin = new Padding(0, 0, 0, 12);
		column.Controls.Add(card);

		void Fit(object sender, EventArgs e)
		{
			// Akışın genişliği kaydırıcı tarafından sabitleniyor; kart da ona uymalı, yoksa
			// kaydırma çubuğu çıkınca sağ kenarı onun altında kalır.
			int width = column.ClientSize.Width - card.Margin.Horizontal - column.Padding.Horizontal;
			if (width > 0 && card.Width != width)
			{
				card.Width = width;
			}
		}

		column.ClientSizeChanged += Fit;
		Fit(null, EventArgs.Empty);
	}

	private static Control Placeholder(string message)
	{
		return new Label
		{
			Dock = DockStyle.Fill,
			Text = message,
			TextAlign = ContentAlignment.MiddleCenter,
			ForeColor = ShellTheme.InkFaint,
			BackColor = ShellTheme.Window,
			Font = ShellTheme.FontBody
		};
	}

	// ─────────────────────────── Ekran Yakalama ───────────────────────────

	private static Control BuildCapturePage()
	{
		TableLayoutPanel page = NewTwoColumnPage(out FlowLayoutPanel left, out FlowLayoutPanel right);

		// ── Genie ──
		ShellCard genie = new ShellCard { IconGlyph = "◎", Title = "Genie" };
		ShellRow start = new ShellRow
		{
			IconGlyph = "▶",
			Title = "EVOX Start Genie",
			Subtitle = "Genie kapandığında yeniden açar"
		};
		ShellIconButton genieGear = new ShellIconButton();
		start.AddToggle(true, delegate { genie.RefreshBadge(); });
		start.AddAccessory(genieGear);

		ShellRow startupRow = new ShellRow { Title = "Genie açılma süresi", Nested = true, Visible = false };
		startupRow.AddAccessory(NewNumeric(60, 0, 600, "sn"));
		genieGear.ToggledChanged += delegate
		{
			startupRow.Visible = genieGear.Toggled;
			genie.PerformLayout();
		};

		ShellRow stopMacros = new ShellRow { IconGlyph = "■", Title = "Genie Durunca Makroları Durdur" };
		stopMacros.AddToggle(true, delegate { genie.RefreshBadge(); });

		genie.AddRow(start);
		genie.AddRow(startupRow);
		genie.AddRow(stopMacros);
		genie.RefreshBadge();
		Add(left, genie);

		// ── Envanter ──
		ShellCard inventory = new ShellCard { IconGlyph = "▤", Title = "Envanter" };
		ShellRow alert = new ShellRow
		{
			IconGlyph = "!",
			Title = "Envanter Yuvası Uyarısı",
			Subtitle = "Şu an 7 boş slot görülüyor"
		};
		alert.AddToggle(true, delegate { inventory.RefreshBadge(); });
		alert.AddAccessory(new ShellIconButton());

		ShellRow vip = new ShellRow
		{
			IconGlyph = "⬓",
			Title = "VIP Key'e Item At",
			Subtitle = "Envanter dolunca kasaya aktarır"
		};
		vip.AddToggle(true, delegate { inventory.RefreshBadge(); });
		vip.AddAccessory(new ShellIconButton());

		ShellRow threshold = new ShellRow { Title = "Boş slot eşiği", Nested = true };
		threshold.AddAccessory(NewNumeric(3, 0, 30));

		inventory.AddRow(alert);
		inventory.AddRow(vip);
		inventory.AddRow(threshold);
		inventory.RefreshBadge();
		Add(left, inventory);

		// ── Bakım ──
		ShellCard maintenance = new ShellCard { IconGlyph = "⚒", Title = "Bakım" };
		AddSimple(maintenance, "⛊", "Repair Armor", true);
		AddSimple(maintenance, "⚔", "Repair Weapons", true);
		AddSimple(maintenance, "✛", "Cure DB", true);
		AddSimple(maintenance, "⌁", "Tomahawk Değiştir", false);
		maintenance.RefreshBadge();
		Add(right, maintenance);

		// ── Parti ──
		ShellCard party = new ShellCard { IconGlyph = "⚑", Title = "Parti" };
		AddSimple(party, "✓", "Partiyi Kabul Et", true);
		AddSimple(party, "☠", "Partide Ölü Varsa", false);
		AddSimple(party, "#", "Parti Kişi Sayısı Kontrolü", false);
		party.RefreshBadge();
		Add(right, party);

		// ── EVOX servisleri ──
		ShellCard evox = new ShellCard { IconGlyph = "✦", Title = "EVOX Servisleri" };
		AddSimple(evox, "↺", "EVOX ReReRe", true);
		AddSimple(evox, "◍", "EVOX Whell Of Fun", false);
		AddSimple(evox, "✖", "Ölüm Onayı (Press OK)", false);
		evox.RefreshBadge();
		Add(right, evox);

		return page;
	}

	// ─────────────────────────────── Makro ───────────────────────────────

	private static Control BuildMacroPage()
	{
		TableLayoutPanel page = NewTwoColumnPage(out FlowLayoutPanel left, out FlowLayoutPanel right);

		ShellCard attack = new ShellCard { IconGlyph = "⚔", Title = "Atak" };

		ShellRow bind = new ShellRow { Title = "Atak Başlat/Durdur" };
		bind.AddAccessory(new KeyBindButton { AssignedKey = Keys.Capital, Width = 104 });

		ShellRow skill = new ShellRow { Title = "Skill", Subtitle = "Gecikme" };
		skill.AddToggle(true);
		skill.AddAccessory(NewNumeric(350, 0, 5000, "ms"));

		ShellRow r = new ShellRow { Title = "R", Subtitle = "Seri: 3 basış" };
		r.AddToggle(true);
		r.AddAccessory(NewNumeric(120, 0, 5000, "ms"));

		ShellRow z = new ShellRow { Title = "Z Spam" };
		z.AddToggle(false);

		ShellRow random = new ShellRow { Title = "Rastgele gecikme" };
		random.AddToggle(false);

		attack.AddRow(bind);
		attack.AddRow(skill);
		attack.AddRow(r);
		attack.AddRow(z);
		attack.AddRow(random);
		Add(left, attack);

		ShellCard general = new ShellCard { IconGlyph = "⌂", Title = "Genel" };
		AddSimple(general, "↯", "TP sonrası Genie başlat", true);

		ShellRow escape = new ShellRow { IconGlyph = "⤢", Title = "Escape" };
		escape.AddToggle(false);
		escape.AddAccessory(new KeyBindButton { Width = 96 });
		general.AddRow(escape);

		AddSimple(general, "⚐", "TP Party", false);
		AddSimple(general, "✚", "Undy / AC", true);
		AddSimple(general, "✈", "Telegram bildirimleri", true);
		AddSimple(general, "⌨", "Otomatik giriş", false);
		general.RefreshBadge();
		Add(right, general);

		return page;
	}

	// ─────────────────────────────── Alanlar ───────────────────────────────

	private static Control BuildAreasPage()
	{
		TableLayoutPanel page = NewTwoColumnPage(out FlowLayoutPanel left, out FlowLayoutPanel right);

		ShellCard areas = new ShellCard { IconGlyph = "▣", Title = "Tarama Alanları", Badge = "14 / 20 çizili" };
		AddArea(areas, "Envanter", "(412,318) – (986,742)", true);
		AddArea(areas, "Genie", "(1204,88) – (1268,152)", true);
		AddArea(areas, "Genie Aktif İkonu", "(1290,92) – (1322,124)", true);
		AddArea(areas, "VIP Key Kutu Butonu", "çizilmemiş", false);
		AddArea(areas, "VIP Key Kaynak Izgara", "çizilmemiş — envanterin üst 3 satırı", false);
		AddArea(areas, "VIP Key Slot Alanı", "çizilmemiş", false);
		Add(left, areas);

		ShellCard preview = new ShellCard { IconGlyph = "◳", Title = "Önizleme" };
		ShellRow shot = new ShellRow { Title = "Seçili alanın ekran görüntüsü", Subtitle = "Envanter · 574 × 424 px", Nested = true };
		preview.AddRow(shot);
		Add(right, preview);

		return page;
	}

	private static void AddArea(ShellCard card, string name, string coords, bool drawn)
	{
		ShellRow row = new ShellRow { Title = name, Subtitle = coords };
		ShellButton draw = new ShellButton { Text = "Çiz", Height = 26 };
		draw.AutoFit();
		row.AddAccessory(draw);
		row.Active = drawn;
		card.AddRow(row);
	}

	// ─────────────────────────────── Durum ───────────────────────────────

	private static Control BuildStatusPage()
	{
		TableLayoutPanel page = NewTwoColumnPage(out FlowLayoutPanel left, out FlowLayoutPanel right);

		ShellCard live = new ShellCard { IconGlyph = "◉", Title = "Canlı Durum" };
		AddStat(live, "Genie", "AÇIK", ShellTheme.Accent);
		AddStat(live, "Atak", "ÇALIŞIYOR", ShellTheme.Accent);
		AddStat(live, "Boş slot", "7", ShellTheme.Ink);
		Add(left, live);

		ShellCard conn = new ShellCard { IconGlyph = "⇄", Title = "Bağlantı" };
		AddStat(conn, "Panel", "BAĞLI DEĞİL", ShellTheme.Warn);
		AddStat(conn, "Aktif servis", "9", ShellTheme.Ink);
		AddStat(conn, "Çalışma süresi", "4s 12dk", ShellTheme.Ink);
		Add(right, conn);

		return page;
	}

	private static void AddStat(ShellCard card, string label, string value, Color color)
	{
		ShellRow row = new ShellRow { Title = label };
		Label v = new Label
		{
			Text = value,
			AutoSize = true,
			ForeColor = color,
			BackColor = Color.Transparent,
			Font = ShellTheme.FontTab
		};
		row.AddAccessory(v);
		card.AddRow(row);
	}

	// ─────────────────────────────── yardımcılar ───────────────────────────────

	private static void AddSimple(ShellCard card, string glyph, string title, bool on)
	{
		ShellRow row = new ShellRow { IconGlyph = glyph, Title = title };
		row.AddToggle(on, delegate { card.RefreshBadge(); });
		card.AddRow(row);
	}

	private static ShellNumeric NewNumeric(int value, int min, int max, string unit = null)
	{
		ShellNumeric numeric = new ShellNumeric
		{
			Minimum = min,
			Maximum = max,
			Unit = unit,
			Width = (unit == null) ? 70 : 86
		};
		numeric.SetValueSilently(value);
		return numeric;
	}
}
