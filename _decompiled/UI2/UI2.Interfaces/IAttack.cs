namespace UI2.Interfaces;

public interface IAttack
{
	void ToggleGenieStarted(bool status);

	void SuspendForItemTransfer();

	void ResumeAfterItemTransfer();
}
