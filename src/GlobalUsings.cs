// UseWindowsForms pulls System.Windows.Forms and System.Drawing into the
// implicit global usings, which collide with WPF's types. Pin the shared
// names to their WPF meaning; WinForms-only types are aliased at their use site.
global using Application = System.Windows.Application;
global using Image = System.Windows.Controls.Image;
global using Button = System.Windows.Controls.Button;
global using TextBox = System.Windows.Controls.TextBox;
global using CheckBox = System.Windows.Controls.CheckBox;
global using ComboBox = System.Windows.Controls.ComboBox;
global using ListBox = System.Windows.Controls.ListBox;
global using MessageBox = System.Windows.MessageBox;
global using HorizontalAlignment = System.Windows.HorizontalAlignment;
global using VerticalAlignment = System.Windows.VerticalAlignment;
global using Orientation = System.Windows.Controls.Orientation;
global using Brushes = System.Windows.Media.Brushes;
