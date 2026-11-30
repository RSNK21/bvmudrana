using System.Runtime.InteropServices;

namespace Extensibility;

[ComVisible(true)]
public enum ext_DisconnectMode
{
	ext_dm_HostShutdown,
	ext_dm_UserClosed
}
