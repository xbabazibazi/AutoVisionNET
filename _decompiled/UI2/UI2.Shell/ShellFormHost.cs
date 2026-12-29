using System;
using System.Collections.Generic;
using System.Windows.Forms;

namespace UI2.Shell;

/// <summary>
/// Mevcut bir <see cref="Form"/>'u kabuk sayfasının içine gömer.
///
/// Servis ve makro panelleri <c>UserControl</c> olduğu için doğrudan taşınabiliyordu; Alanlar,
/// Şablonlar, Durum, Loglar ve Client ise tam birer pencere. İçlerinden yalnızca içerik panelini
/// çekmek denenebilirdi ama beşi de farklı kurulmuş - <c>ClientForm</c>'un tek bir içerik kabı
/// bile yok, beş kardeş panel var. Formun tamamını gömmek hem uniform hem de her pencerenin iç
/// yapısını bilmeyi gerektirmiyor.
///
/// Ödünç alma mantığı aynı: pencereler bu sınıfın malı değil. <see cref="Release"/> çağrılmadan
/// kabuk kapanırsa <c>Form.Close()</c> onları da yok eder.
/// </summary>
public class ShellFormHost : Panel
{
	/// <summary>
	/// Gömülüyken gizlenecek başlık öğelerinin adları. Kabuk zaten sekmede başlığı gösteriyor,
	/// ve bu pencerelerin kendi "gizle/kapat" düğmeleri gömülüyken sekmeyi boşaltmaktan başka
	/// bir işe yaramaz - yani sadece gereksiz değil, zararlı.
	/// </summary>
	private static readonly string[] ChromeNames = { "headerPanel", "lblTitle", "btnHide", "btnClose" };

	private readonly List<Control> _hiddenChrome = new List<Control>();

	private Form _form;
	private bool _wasTopLevel;
	private DockStyle _originalDock;

	public ShellFormHost()
	{
		BackColor = ShellTheme.Window;
		Dock = DockStyle.Fill;
	}

	public Form HostedForm => _form;

	public void Embed(Form form)
	{
		if (form == null || form.IsDisposed || _form != null)
		{
			return;
		}

		_form = form;
		_wasTopLevel = form.TopLevel;
		_originalDock = form.Dock;

		// Önce gizle: görünür bir pencereyi TopLevel'dan çıkarmak kabul edilmiyor.
		form.Hide();
		form.TopLevel = false;
		form.Dock = DockStyle.Fill;
		HideChrome(form);
		Controls.Add(form);
		form.Show();
	}

	/// <summary>
	/// Pencereyi söker ve gömülmeden önceki haline döndürür. Bu çağrılmadan pencere tekrar
	/// kendi başına açılamaz: <c>TopLevel = false</c> kalmış bir forma <c>Show()</c> demek
	/// çalışmaz, yani Menü'den "Loglar" dendiğinde hiçbir şey olmaz.
	/// </summary>
	public void Release()
	{
		if (_form == null)
		{
			return;
		}
		Form form = _form;
		_form = null;

		try
		{
			if (!form.IsDisposed)
			{
				form.Hide();
				Controls.Remove(form);
				form.Dock = _originalDock;
				form.TopLevel = _wasTopLevel;
			}
		}
		finally
		{
			RestoreChrome();
		}
	}

	private void HideChrome(Form form)
	{
		foreach (Control control in form.Controls)
		{
			if (Array.IndexOf(ChromeNames, control.Name) < 0)
			{
				continue;
			}
			// Burada "zaten gizli miydi" diye SORULMUYOR, çünkü sorulamaz: Control.Visible
			// etkin görünürlüğü döndürür, yani kontrolün kendi bayrağını değil, bütün ata
			// zincirininkini. Form henüz gösterilmemişken cevap her zaman false olur ve
			// "görünür olanları gizle" filtresi hiçbir şeyi gizlemez. Bu öğeler tasarımcıda
			// görünür tanımlı olduğu için koşulsuz gizleyip koşulsuz geri getiriyoruz.
			control.Visible = false;
			_hiddenChrome.Add(control);
		}
	}

	private void RestoreChrome()
	{
		foreach (Control control in _hiddenChrome)
		{
			if (!control.IsDisposed)
			{
				control.Visible = true;
			}
		}
		_hiddenChrome.Clear();
	}

	protected override void Dispose(bool disposing)
	{
		// Son çare: kabuk bir şekilde Release çağrılmadan kapanırsa pencereyi yine de kurtar,
		// yoksa Panel'in dispose'u onu da yok eder.
		if (disposing)
		{
			Release();
		}
		base.Dispose(disposing);
	}
}
