using System.Runtime.InteropServices;

namespace Extensibility;

[ComVisible(true)]
public enum ext_ConnectMode
{
	ext_cm_AfterStartup,
	ext_cm_Startup,
	ext_cm_External,
	ext_cm_CommandLine
}
