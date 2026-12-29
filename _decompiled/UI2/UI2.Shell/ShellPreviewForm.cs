using System;
using System.Drawing;
using System.Windows.Forms;

namespace UI2.Shell;

/// <summary>
/// Temalı kontrollerin canlı önizlemesi. Hiçbir ayara yazmaz, hiçbir iş akışını başlatmaz -
/// tek işi kontrolleri gerçek ekranda, gerçek fontla ve gerçek DPI'da göstermek, böylece
/// maketle karşılaştırılabilsin.
///
/// Üretim akışına bağlı değil. Görmek için Form1'in Araçlar menüsüne tek satır eklemek yeterli:
///     new UI2.Shell.ShellPreviewForm().Show();
/// Kabuk gerçekten devreye girdiğinde bu dosya silinir.
/// </summary>
public class ShellPreviewForm : Form
{
	private readonly ShellTabStrip _tabs = new ShellTabStrip();
	private readonly FlowLayoutPanel _left = NewColumn();
	private readonly FlowLayoutPanel _right = NewColumn();
	private readonly TableLayoutPanel _columns = new TableLayoutPanel();

	public ShellPreviewForm()
	{
		Text = "EVOX — yeni arayüz önizlemesi";
		BackColor = ShellTheme.Window;
		ForeColor = ShellTheme.Ink;
		Font = ShellTheme.FontBody;
		ClientSize = new Size(880, 620);
		StartPosition = FormStartPosition.CenterScreen;
		DoubleBuffered = true;

		_tabs.Dock = DockStyle.Top;
		_tabs.SetTabs("Ekran Yakalama", "Makro", "Alanlar", "Şablonlar", "Durum", "Loglar");
		_tabs.ActionGlyph = "▶";
		_tabs.SelectedIndexChanged += delegate
		{
			// Önizlemede sayfa yok; seçim gerçekten değişiyor mu diye başlıktan bakılsın.
			Text = "EVOX — yeni arayüz önizlemesi · " + _tabs.SelectedTab;
		};

		_columns.Dock = DockStyle.Fill;
		_columns.ColumnCount = 2;
		_columns.RowCount = 1;
		_columns.Padding = new Padding(14);
		_columns.BackColor = ShellTheme.Window;
		_columns.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
		_columns.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
		_columns.Controls.Add(_left, 0, 0);
		_columns.Controls.Add(_right, 1, 0);

		Controls.Add(_columns);
		Controls.Add(_tabs);

		BuildGenieCard();
		BuildInventoryCard();
		BuildMaintenanceCard();
		BuildAttackCard();
	}

	private static FlowLayoutPanel NewColumn()
	{
		return new FlowLayoutPanel
		{
			Dock = DockStyle.Fill,
			FlowDirection = FlowDirection.TopDown,
			WrapContents = false,
			AutoScroll = true,
			BackColor = ShellTheme.Window,
			Padding = new Padding(0)
		};
	}

	/// <summary>
	/// Kartı sütuna ekler ve genişliğini sütuna bağlar. FlowLayoutPanel çocuğun genişliğini
	/// kendiliğinden ayarlamaz (Dock/Anchor TopDown akışında işe yaramaz), o yüzden sütun her
	/// boyutlandığında elle set ediliyor; dikey kaydırma çubuğu çıktığında da daralması gerekiyor.
	/// </summary>
	private static void Add(FlowLayoutPanel column, ShellCard card)
	{
		card.Margin = new Padding(0, 0, 0, 12);
		column.Controls.Add(card);

		void Fit(object sender, EventArgs e)
		{
			int width = column.ClientSize.Width - card.Margin.Horizontal;
			if (width > 0 && card.Width != width)
			{
				card.Width = width;
			}
		}

		column.ClientSizeChanged += Fit;
		Fit(null, EventArgs.Empty);
	}

	private void BuildGenieCard()
	{
		ShellCard card = new ShellCard { IconGlyph = "◎", Title = "Genie" };

		ShellRow start = new ShellRow
		{
			IconGlyph = "▶",
			Title = "EVOX Start Genie",
			Subtitle = "Genie kapandığında yeniden açar"
		};
		ShellIconButton gear = new ShellIconButton();
		start.AddToggle(true, delegate { card.RefreshBadge(); });
		start.AddAccessory(gear);

		ShellRow startupRow = new ShellRow { Title = "Genie açılma süresi", Nested = true, Visible = false };
		startupRow.AddAccessory(NewNumeric(60, 0, 600, "sn"));
		gear.ToggledChanged += delegate
		{
			startupRow.Visible = gear.Toggled;
			card.PerformLayout();
		};

		ShellRow stopMacros = new ShellRow { IconGlyph = "■", Title = "Genie Durunca Makroları Durdur" };
		stopMacros.AddToggle(true, delegate { card.RefreshBadge(); });

		card.AddRow(start);
		card.AddRow(startupRow);
		card.AddRow(stopMacros);
		card.RefreshBadge();
		Add(_left, card);
	}

	private void BuildInventoryCard()
	{
		ShellCard card = new ShellCard { IconGlyph = "▤", Title = "Envanter" };

		ShellRow alert = new ShellRow
		{
			IconGlyph = "!",
			Title = "Envanter Yuvası Uyarısı",
			Subtitle = "Şu an 7 boş slot görülüyor"
		};
		alert.AddToggle(true, delegate { card.RefreshBadge(); });
		alert.AddAccessory(new ShellIconButton());

		ShellRow vip = new ShellRow
		{
			IconGlyph = "⬓",
			Title = "VIP Key'e Item At",
			Subtitle = "Envanter dolunca kasaya aktarır"
		};
		vip.AddToggle(true, delegate { card.RefreshBadge(); });
		vip.AddAccessory(new ShellIconButton());

		ShellRow threshold = new ShellRow { Title = "Boş slot eşiği", Nested = true };
		threshold.AddAccessory(NewNumeric(3, 0, 30));

		card.AddRow(alert);
		card.AddRow(vip);
		card.AddRow(threshold);
		card.RefreshBadge();
		Add(_left, card);
	}

	private void BuildMaintenanceCard()
	{
		ShellCard card = new ShellCard { IconGlyph = "⚒", Title = "Bakım" };
		AddSimple(card, "⛊", "Repair Armor", true);
		AddSimple(card, "⚔", "Repair Weapons", true);
		AddSimple(card, "✛", "Cure DB", true);
		AddSimple(card, "⌁", "Tomahawk Değiştir", false);
		card.RefreshBadge();
		Add(_right, card);
	}

	private void BuildAttackCard()
	{
		ShellCard card = new ShellCard { IconGlyph = "⚔", Title = "Atak" };

		ShellRow bind = new ShellRow { Title = "Atak Başlat/Durdur" };
		KeyBindButton key = new KeyBindButton { AssignedKey = Keys.Capital, Width = 104 };
		bind.AddAccessory(key);

		ShellRow skill = new ShellRow { Title = "Skill", Subtitle = "Gecikme" };
		skill.AddToggle(true);
		skill.AddAccessory(NewNumeric(350, 0, 5000, "ms"));

		ShellRow spam = new ShellRow { Title = "Z Spam" };
		spam.AddToggle(false);

		card.AddRow(bind);
		card.AddRow(skill);
		card.AddRow(spam);
		Add(_right, card);
	}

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
