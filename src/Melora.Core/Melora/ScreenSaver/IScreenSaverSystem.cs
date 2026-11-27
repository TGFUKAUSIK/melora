namespace Melora.ScreenSaver;

public interface IScreenSaverSystem
{
	string? Get(string name);

	void Set(string name, string? value);

	ScreenSaverLive Live();

	bool SetLive(ScreenSaverLive live, bool persist, bool broadcast);

	string ShortPath(string path);

	bool PolicySets(string name);
}
