using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace UI2.Shell;

/// <summary>
/// Kabuk sayfalarını kuran yardımcılar.
///
/// Bu aşamada sayfalar mevcut <c>UserControl</c>'leri olduğu gibi barındırıyor - yeniden
/// yazılmıyor, yeniden üretilmiyor, yalnızca taşınıyorlar. Böylece kabuk tek seferde devreye
/// girebiliyor ve kontrollerin yeni temaya boyanması ayrı ayrı, geri alınabilir adımlar halinde
/// yapılabiliyor.
/// </summary>
internal static class ShellPages
{
	/// <summary>
	/// Verilen kontrolleri kendi doğal boyutlarında, sığdıkça yan yana saran kaydırılabilir bir
	/// sayfaya yerleştirir.
	///
	/// Kontroller esnetilmiyor: içlerindeki çocuklar mutlak konumlu (ör. checkActive (20,25)'te),
	/// yani genişletmek onları ortada bırakıp sağda boşluk yaratırdı. Doğal boyutta bırakıp
	/// sarmak, pencere büyüdükçe daha fazla kontrolü yan yana göstermek demek - eski listede
	/// aynı anda yalnızca bir tanesi görünüyordu.
	/// </summary>
	public static Control HostControls(IEnumerable<Control> controls)
	{
		FlowLayoutPanel flow = new FlowLayoutPanel
		{
			FlowDirection = FlowDirection.LeftToRight,
			WrapContents = true,
			AutoSize = true,
			AutoSizeMode = AutoSizeMode.GrowAndShrink,
			BackColor = ShellTheme.Window,
			Padding = new Padding(10)
		};

		foreach (Control control in controls)
		{
			if (control == null)
			{
				continue;
			}
			// Eski pencereler bunları Dock.Fill ile yerleştiriyor olabilir; akış düzeninde Dock
			// kontrolü tüm satırı kaplatır ve sarma bozulur.
			control.Dock = DockStyle.None;
			control.Margin = new Padding(6);
			control.Visible = true;
			flow.Controls.Add(control);
		}

		// AutoScroll yerine kendi kaydırıcımız: sistem çubukları koyu temayı tanımıyor.
		ShellScrollPanel scroll = new ShellScrollPanel { Dock = DockStyle.Fill };
		scroll.SetContent(flow);
		return scroll;
	}

	/// <summary>
	/// Henüz kabuğa taşınmamış bölümler için: ne olduğunu söyleyen bir satır ve eski pencereyi
	/// açan bir düğme.
	///
	/// Kabuk açılırken eski pencereler gizleniyor; bu düğme olmasaydı Alanlar, Şablonlar gibi
	/// bölümlere kabuk modundayken hiç ulaşılamazdı - yani kabuğu açmak özellik kaybı olurdu.
	/// </summary>
	public static Control LinkToLegacyWindow(string description, string buttonText, EventHandler onOpen)
	{
		Panel page = new Panel
		{
			Dock = DockStyle.Fill,
			BackColor = ShellTheme.Window
		};

		Label label = new Label
		{
			Text = description,
			AutoSize = true,
			ForeColor = ShellTheme.InkDim,
			BackColor = ShellTheme.Window,
			Font = ShellTheme.FontBody
		};

		ShellButton open = new ShellButton { Text = buttonText, Glyph = "↗" };
		if (onOpen != null)
		{
			open.Click += onOpen;
		}

		page.Controls.Add(label);
		page.Controls.Add(open);

		void Center(object sender, EventArgs e)
		{
			int totalHeight = label.Height + 14 + open.Height;
			int top = Math.Max(20, (page.ClientSize.Height - totalHeight) / 2);
			label.Location = new Point((page.ClientSize.Width - label.Width) / 2, top);
			open.Location = new Point((page.ClientSize.Width - open.Width) / 2, top + label.Height + 14);
		}

		page.ClientSizeChanged += Center;
		page.HandleCreated += Center;
		Center(null, EventArgs.Empty);

		return page;
	}
}
