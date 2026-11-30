using System.Collections.Generic;

namespace Brahmavidya.Kannada;

public sealed class Result
{
	public string Text;

	public List<Unknown> Unknown = new List<Unknown>();

	public List<Piece> Pieces;

	public bool Clean => Unknown.Count == 0;
}
