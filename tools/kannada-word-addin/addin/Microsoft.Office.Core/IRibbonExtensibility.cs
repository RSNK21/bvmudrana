using System.Runtime.InteropServices;

namespace Microsoft.Office.Core;

[ComImport]
[ComVisible(true)]
[Guid("000C0396-0000-0000-C000-000000000046")]
[InterfaceType(ComInterfaceType.InterfaceIsDual)]
public interface IRibbonExtensibility
{
	[DispId(1)]
	string GetCustomUI([In][MarshalAs(UnmanagedType.BStr)] string RibbonID);
}
