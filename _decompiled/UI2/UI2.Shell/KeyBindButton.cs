using System;
using System.Drawing;
using System.Windows.Forms;

namespace UI2.Shell;

public class KeyAssignedEventArgs : EventArgs
{
	public Keys Key { get; }

	public KeyAssignedEventArgs(Keys key)
	{
		Key = key;
	}
}

/// <summary>
/// Tuş atama düğmesi — maketteki "CAPS LOCK" / "TUŞ SEÇ" butonu. Tıklanınca yakalama moduna
/// girer, basılan ilk tuşu atar.
///
/// Tuşları <see cref="ProcessCmdKey"/> üzerinden yakalıyor, <c>KeyDown</c> üzerinden değil:
/// bu kontrolün var olma sebebi CAPS LOCK, TAB, F1, ESC gibi tuşları atayabilmek ve bunların
/// hepsi normal klavye yolunda forma ya da pencere yöneticisine gider, <c>KeyDown</c>'a hiç
/// ulaşmaz. <c>ProcessCmdKey</c> bu dağıtımdan önce çalışan tek yer.
/// </summary>
public class KeyBindButton : Control
{
	private const string CapturingText = "TUŞA BAS…";

	private const string UnsetText = "TUŞ SEÇ";

	private Keys _assignedKey = Keys.None;

	private bool _capturing;

	private bool _hover;

	public event EventHandler<KeyAssignedEventArgs> KeyAssigned;

	public KeyBindButton()
	{
		SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint
			| ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw
			| ControlStyles.SupportsTransparentBackColor, true);
		Size = new Size(96, 28);
		Cursor = Cursors.Hand;
		TabStop = true;
		BackColor = Color.Transparent;
	}

	public Keys AssignedKey
	{
		get
		{
			return _assignedKey;
		}
		set
		{
			_assignedKey = value;
			_capturing = false;
			Invalidate();
		}
	}

	/// <summary>Düğmenin üstünde yazan metin: atanmışsa tuş adı, değilse "TUŞ SEÇ".</summary>
	public string DisplayText
	{
		get
		{
			if (_capturing)
			{
				return CapturingText;
			}
			return (_assignedKey == Keys.None) ? UnsetText : Describe(_assignedKey);
		}
	}

	/// <summary>Tuşu operatörün tanıyacağı biçimde yazar - <c>Keys.Capital</c> değil "CAPS LOCK".</summary>
	public static string Describe(Keys key)
	{
		switch (key)
		{
			case Keys.None: return UnsetText;
			case Keys.Capital: return "CAPS LOCK";
			case Keys.Space: return "SPACE";
			case Keys.Return: return "ENTER";
			case Keys.Escape: return "ESC";
			case Keys.Tab: return "TAB";
			case Keys.Back: return "BACKSPACE";
			case Keys.Oemtilde: return "~";
			case Keys.OemMinus: return "-";
			case Keys.Oemplus: return "+";
			default:
				string name = key.ToString();
				// "D1".."D0" sayı sırası tuşlarıdır; kullanıcıya "1" demek lazım.
				if (name.Length == 2 && name[0] == 'D' && char.IsDigit(name[1]))
				{
					return name.Substring(1);
				}
				if (name.StartsWith("NumPad", StringComparison.Ordinal))
				{
					return "NUM " + name.Substring(6);
				}
				return name.ToUpperInvariant();
		}
	}

	protected override void OnClick(EventArgs e)
	{
		_capturing = !_capturing;
		Focus();
		Invalidate();
		base.OnClick(e);
	}

	protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
	{
		if (!_capturing)
		{
			return base.ProcessCmdKey(ref msg, keyData);
		}

		// Değiştirici tuşların kendisi tek başına atanamaz: kullanıcı Ctrl+Bir şeye basarken
		// araya düşen Ctrl'yi atamak, istediği kombinasyonu daima bozardı.
		Keys key = keyData & Keys.KeyCode;
		if (key == Keys.ControlKey || key == Keys.ShiftKey || key == Keys.Menu)
		{
			return true;
		}

		_capturing = false;
		if (key != Keys.Escape)
		{
			_assignedKey = keyData;
			KeyAssigned?.Invoke(this, new KeyAssignedEventArgs(keyData));
		}
		Invalidate();
		return true;
	}

	protected override void OnLostFocus(EventArgs e)
	{
		// Odak başka yere giderken yakalama modunda kalmak, bir sonraki tuşun sessizce buraya
		// atanmasına yol açardı.
		_capturing = false;
		Invalidate();
		base.OnLostFocus(e);
	}

	protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }

	protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

	protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }

	protected override void OnPaint(PaintEventArgs e)
	{
		Graphics g = e.Graphics;
		g.Clear(ShellTheme.BackdropOf(this));
		ShellTheme.Smooth(g);

		bool assigned = _assignedKey != Keys.None;
		Color border = _capturing ? ShellTheme.Warn
			: assigned ? ShellTheme.AccentDim
			: ShellTheme.Line;
		Color text = _capturing ? ShellTheme.Warn
			: assigned ? ShellTheme.Ink
			: ShellTheme.InkFaint;
		Color fill = (_hover || _capturing) ? ShellTheme.AccentGhost : Color.Transparent;

		RectangleF r = new RectangleF(0f, 0f, Width, Height);
		if (fill != Color.Transparent)
		{
			ShellTheme.FillRounded(g, r, 7f, fill, border);
		}
		else
		{
			using var path = ShellTheme.RoundedRect(new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f), 7f);
			if (path.PointCount > 0)
			{
				using Pen pen = new Pen(border, 1f);
				g.DrawPath(pen, path);
			}
		}

		TextRenderer.DrawText(g, DisplayText, ShellTheme.FontKey, new Rectangle(0, 0, Width, Height),
			text, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);

		if (Focused && !_capturing)
		{
			using Pen pen = new Pen(ShellTheme.Accent, 1f);
			using var path = ShellTheme.RoundedRect(new RectangleF(-1.5f, -1.5f, Width + 2f, Height + 2f), 8f);
			if (path.PointCount > 0)
			{
				g.DrawPath(pen, path);
			}
		}
	}
}
