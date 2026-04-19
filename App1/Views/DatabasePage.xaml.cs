using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Windows.UI;
using SQLite;
using SQLitePCL;

namespace App1.Views
{
    public sealed partial class DatabasePage : Page
    {
        private string? _selectedTable;
        private List<string> _columns = new();

        public DatabasePage()
        {
            this.InitializeComponent();
            _ = LoadTablesAsync();
        }

        private async Task LoadTablesAsync()
        {
            try
            {
                var db = DataStore.Instance.Database;
                // Obtener nombres de todas las tablas del usuario
                var tables = await db.QueryAsync<TableInfo>("SELECT name FROM sqlite_master WHERE type='table' AND name NOT LIKE 'sqlite_%' ORDER BY name");
                TableComboBox.ItemsSource = tables.Select(t => t.name).ToList();
            }
            catch (Exception ex)
            {
                OverlayText.Text = $"Error al cargar tablas: {ex.Message}";
                OverlayIcon.Glyph = "\uE783";
            }
        }

        private async void TableComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (TableComboBox.SelectedItem is string tableName)
            {
                _selectedTable = tableName;
                await RefreshDataAsync();
            }
        }

        private async void BtnRefrescar_Click(object sender, RoutedEventArgs e)
        {
            await RefreshDataAsync();
        }

        private async Task RefreshDataAsync()
        {
            if (string.IsNullOrEmpty(_selectedTable)) return;

            EmptyOrLoadingOverlay.Visibility = Microsoft.UI.Xaml.Visibility.Visible;
            LoadingRing.IsActive = true;
            LoadingRing.Visibility = Microsoft.UI.Xaml.Visibility.Visible;
            OverlayText.Text = "Cargando datos...";
            
            try
            {
                var db = DataStore.Instance.Database;
                
                // 1. Obtener información de columnas
                List<ColumnInfo> colInfo = await db.QueryAsync<ColumnInfo>($"PRAGMA table_info('{_selectedTable}')");
                _columns = colInfo.Select(c => c.name).ToList();
                ColsCountText.Text = _columns.Count.ToString();

                // 2. Preparar el encabezado
                HeaderGrid.ColumnDefinitions.Clear();
                HeaderGrid.Children.Clear();
                foreach (var col in _columns)
                {
                    HeaderGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(150, GridUnitType.Pixel) });
                    var tb = new TextBlock
                    {
                        Text = col.ToUpper(),
                        FontSize = 10,
                        FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
                        Foreground = new SolidColorBrush(Color.FromArgb(255, 100, 116, 139)),
                        Margin = new Thickness(10, 0, 10, 0),
                        CharacterSpacing = 50
                    };
                    Grid.SetColumn(tb, HeaderGrid.ColumnDefinitions.Count - 1);
                    HeaderGrid.Children.Add(tb);
                }

                // 3. Obtener los datos
                var conn = db.GetConnection();
                var query = $"SELECT * FROM {_selectedTable}";
                
                List<List<string>> results = await Task.Run(() => {
                    var list = new List<List<string>>();
                    sqlite3_stmt stm;
                    int rc = SQLitePCL.raw.sqlite3_prepare_v2(conn.Handle, query, out stm);
                    if (rc == SQLitePCL.raw.SQLITE_OK)
                    {
                        try
                        {
                            int colCount = SQLitePCL.raw.sqlite3_column_count(stm);
                            while (SQLitePCL.raw.sqlite3_step(stm) == SQLitePCL.raw.SQLITE_ROW)
                            {
                                var row = new List<string>();
                                for (int i = 0; i < colCount; i++)
                                {
                                    var txt = SQLitePCL.raw.sqlite3_column_text(stm, i).utf8_to_string();
                                    row.Add(txt ?? "NULL");
                                }
                                list.Add(row);
                            }
                        }
                        finally
                        {
                            SQLitePCL.raw.sqlite3_finalize(stm);
                        }
                    }
                    return list;
                });

                RowsCountText.Text = results.Count.ToString();
                RowsStackPanel.Children.Clear();

                foreach (List<string> rowData in results)
                {
                    var rowGrid = new Grid();
                    for (int i = 0; i < _columns.Count; i++)
                    {
                        rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(150, GridUnitType.Pixel) });
                        var val = rowData[i];
                        var tb = new TextBlock
                        {
                            Text = val,
                            FontSize = 13,
                            Foreground = new SolidColorBrush(Color.FromArgb(255, 30, 41, 59)),
                            Margin = new Thickness(10, 0, 10, 0),
                            TextTrimming = TextTrimming.CharacterEllipsis,
                            VerticalAlignment = VerticalAlignment.Center
                        };
                        Grid.SetColumn(tb, i);
                        rowGrid.Children.Add(tb);
                    }

                    var border = new Border
                    {
                        Padding = new Thickness(10, 12, 10, 12),
                        BorderBrush = new SolidColorBrush(Color.FromArgb(255, 241, 245, 249)),
                        BorderThickness = new Thickness(0, 0, 0, 1),
                        Child = rowGrid
                    };
                    RowsStackPanel.Children.Add(border);
                }

                EmptyOrLoadingOverlay.Visibility = results.Any() ? Microsoft.UI.Xaml.Visibility.Collapsed : Microsoft.UI.Xaml.Visibility.Visible;
                if (!results.Any())
                {
                    OverlayText.Text = "Esta tabla no tiene registros";
                    OverlayIcon.Glyph = "\uE9CE";
                    LoadingRing.IsActive = false;
                    LoadingRing.Visibility = Microsoft.UI.Xaml.Visibility.Collapsed;
                }
            }
            catch (Exception ex)
            {
                OverlayText.Text = $"Error: {ex.Message}";
                OverlayIcon.Glyph = "\uE783";
                LoadingRing.IsActive = false;
                LoadingRing.Visibility = Microsoft.UI.Xaml.Visibility.Collapsed;
            }
        }

        private class TableInfo { public string name { get; set; } = ""; }
        private class ColumnInfo { public string name { get; set; } = ""; }
    }
}
