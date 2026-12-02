namespace HackMaster.Domain;

/// <summary>Bloque de la descripción de un conjuro (F009, FR-010).</summary>
public abstract record DescriptionBlock;

/// <summary>Una línea de texto. En el documento del usuario cada línea es un párrafo.</summary>
public sealed record DescriptionParagraph(string Text) : DescriptionBlock;

/// <summary>Lista de líneas que empiezan por «- ».</summary>
public sealed record DescriptionList(IReadOnlyList<string> Items) : DescriptionBlock;

/// <summary>Tabla con barras verticales: la primera fila es la cabecera.</summary>
public sealed record DescriptionTable(IReadOnlyList<string> Header, IReadOnlyList<IReadOnlyList<string>> Rows) : DescriptionBlock;

/// <summary>Estilo de un trozo de texto.</summary>
public enum InlineStyle
{
    Plain,
    Emphasis,
    Strong,
}

/// <summary>Trozo de una línea con su estilo.</summary>
public sealed record InlineSegment(string Text, InlineStyle Style);

/// <summary>
/// Lee la descripción de un conjuro, escrita en el Markdown sencillo del documento del usuario
/// (F009, FR-010): párrafos, listas con guion, tablas con barras y cursivas o negritas con
/// asteriscos. No admite HTML: todo se muestra como texto.
/// </summary>
public static class SpellDescription
{
    public static IReadOnlyList<DescriptionBlock> Parse(string? text)
    {
        var blocks = new List<DescriptionBlock>();
        if (string.IsNullOrWhiteSpace(text))
        {
            return blocks;
        }

        List<string>? items = null;
        List<IReadOnlyList<string>>? tableRows = null;
        var headerless = false;
        var separated = false;

        void Close()
        {
            if (items is not null)
            {
                blocks.Add(new DescriptionList(items));
                items = null;
            }

            if (tableRows is not null)
            {
                blocks.Add(headerless
                    ? new DescriptionTable([], tableRows)
                    : new DescriptionTable(tableRows[0], tableRows.GetRange(1, tableRows.Count - 1)));
                tableRows = null;
                separated = false;
            }
        }

        foreach (var raw in text.Split('\n'))
        {
            var line = raw.Trim();
            if (line.StartsWith('|'))
            {
                if (items is not null)
                {
                    Close();
                }

                // La fila de guiones solo separa la cabecera: justo después de ella o, si la tabla
                // no tiene cabecera, como primera fila.
                var cells = Cells(line);
                if (cells.All(IsSeparator) && !separated && tableRows is null or { Count: 1 })
                {
                    headerless = tableRows is null;
                    separated = true;
                    tableRows ??= [];
                    continue;
                }

                if (tableRows is null)
                {
                    headerless = false;
                    separated = false;
                    tableRows = [];
                }

                tableRows.Add(cells);
                continue;
            }

            if (line.StartsWith("- ", StringComparison.Ordinal))
            {
                if (tableRows is not null)
                {
                    Close();
                }

                (items ??= []).Add(line[2..].Trim());
                continue;
            }

            Close();
            if (line.Length > 0)
            {
                blocks.Add(new DescriptionParagraph(line));
            }
        }

        Close();
        return blocks;
    }

    /// <summary>Parte una línea en trozos normales, en cursiva (<c>*…*</c>) y en negrita (<c>**…**</c>).</summary>
    public static IReadOnlyList<InlineSegment> Inline(string text)
    {
        var segments = new List<InlineSegment>();
        var plainStart = 0;
        var position = 0;
        while (position < text.Length)
        {
            if (text[position] != '*')
            {
                position++;
                continue;
            }

            var marker = position + 1 < text.Length && text[position + 1] == '*' ? "**" : "*";
            var contentStart = position + marker.Length;
            var end = contentStart < text.Length && !char.IsWhiteSpace(text[contentStart])
                ? text.IndexOf(marker, contentStart, StringComparison.Ordinal)
                : -1;
            if (end <= contentStart || char.IsWhiteSpace(text[end - 1]))
            {
                position += marker.Length;
                continue;
            }

            if (position > plainStart)
            {
                segments.Add(new InlineSegment(text[plainStart..position], InlineStyle.Plain));
            }

            segments.Add(new InlineSegment(text[contentStart..end], marker == "**" ? InlineStyle.Strong : InlineStyle.Emphasis));
            position = end + marker.Length;
            plainStart = position;
        }

        if (plainStart < text.Length || segments.Count == 0)
        {
            segments.Add(new InlineSegment(text[plainStart..], InlineStyle.Plain));
        }

        return segments;
    }

    private static string[] Cells(string line)
    {
        var inner = line[1..];
        if (inner.EndsWith('|'))
        {
            inner = inner[..^1];
        }

        return [.. inner.Split('|').Select(cell => cell.Trim())];
    }

    private static bool IsSeparator(string cell) =>
        cell.Length > 0 && cell.Trim(':').Length > 0 && cell.Trim(':').All(character => character == '-');
}
