namespace ErpSerramenti.Desktop.ViewModels;

public sealed partial class PriceTableEditorViewModel
{
    /// <summary>
    /// Cambia la larghezza della colonna indicata usando il valore in <see cref="PriceTableEditorViewModel.NewWidthMm"/>.
    /// </summary>
    /// <param name="columnIndex">Indice della colonna da modificare.</param>
    public void ChangeWidthAt(int columnIndex)
    {
        if (columnIndex < 0 || columnIndex >= Widths.Count)
        {
            ErrorMessage = "Seleziona una cella della colonna da cambiare.";
            return;
        }

        if (NewWidthMm is null or <= 0)
        {
            ErrorMessage = "Scrivi la nuova larghezza nel campo Larghezza mm.";
            return;
        }

        int w = (int)NewWidthMm.Value;

        if (Widths.Where((existing, i) => existing == w && i != columnIndex).Any())
        {
            ErrorMessage = $"Larghezza {w} già presente.";
            return;
        }

        int oldWidth = Widths[columnIndex];

        // Collect cell texts per row before removing the column
        var cellTexts = Rows.ToDictionary(
            r => r,
            r => r.Cells.Count > columnIndex ? r.Cells[columnIndex].Text : string.Empty);

        // Remove column from each row
        foreach (var row in Rows)
        {
            if (columnIndex < row.Cells.Count)
                row.Cells.RemoveAt(columnIndex);
        }

        // Remove width from collection
        Widths.RemoveAt(columnIndex);

        // Find insertion position to keep Widths sorted ascending
        int insertIndex = 0;
        while (insertIndex < Widths.Count && Widths[insertIndex] < w)
            insertIndex++;

        Widths.Insert(insertIndex, w);

        // Re-insert cell with preserved text at the new position
        foreach (var row in Rows)
        {
            var cell = new PriceGridCellViewModel { Text = cellTexts[row] };
            HookCell(cell);
            row.Cells.Insert(insertIndex, cell);
        }

        ColumnsChanged?.Invoke(this, EventArgs.Empty);
        IsDirty = true;
        NewWidthMm = null;
        StatusMessage = $"Colonna cambiata in {w} mm.";
    }

    /// <summary>
    /// Cambia l'altezza della riga indicata usando il valore in <see cref="PriceTableEditorViewModel.NewHeightMm"/>.
    /// </summary>
    /// <param name="row">La riga da modificare, oppure <c>null</c> se nessuna riga è selezionata.</param>
    public void ChangeHeight(PriceGridRowViewModel? row)
    {
        if (row is null)
        {
            ErrorMessage = "Seleziona una cella della riga da cambiare.";
            return;
        }

        if (NewHeightMm is null or <= 0)
        {
            ErrorMessage = "Scrivi la nuova altezza nel campo Altezza mm.";
            return;
        }

        int h = (int)NewHeightMm.Value;

        if (Rows.Any(r => r.HeightMm == h && !ReferenceEquals(r, row)))
        {
            ErrorMessage = $"Altezza {h} già presente.";
            return;
        }

        // Collect cell texts from the old row
        var cellTexts = row.Cells.Select(c => c.Text).ToList();

        // Create new row with the desired height
        var newRow = new PriceGridRowViewModel(h, 0);

        // Copy texts and hook cells
        for (int i = 0; i < cellTexts.Count; i++)
        {
            var cell = new PriceGridCellViewModel { Text = cellTexts[i] };
            HookCell(cell);
            newRow.Cells.Add(cell);
        }

        // Remove old row and insert new row in ascending height order
        int oldIndex = Rows.IndexOf(row);
        Rows.RemoveAt(oldIndex);

        int insertIndex = oldIndex;
        while (insertIndex < Rows.Count && Rows[insertIndex].HeightMm < h)
            insertIndex++;

        Rows.Insert(insertIndex, newRow);

        IsDirty = true;
        NewHeightMm = null;
        StatusMessage = $"Riga cambiata in {h} mm.";
    }
}
