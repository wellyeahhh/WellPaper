using System;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace WellPaper.Helpers
{
    public static class MarkdownNotesBuilder
    {
        private static readonly Regex InlinePattern = new Regex(
            @"\*\*(.+?)\*\*|__(.+?)__|`([^`]+)`|\[([^\]]+)\]\(([^)]+)\)",
            RegexOptions.Compiled);

        private static readonly Regex OrderedListPattern = new Regex(
            @"^(\d+)\.\s+(.*)$",
            RegexOptions.Compiled);

        public static void Populate(
            StackPanel panel,
            string markdown,
            Brush primaryBrush,
            Brush secondaryBrush,
            Brush accentBrush)
        {
            panel.Children.Clear();
            if (string.IsNullOrWhiteSpace(markdown))
            {
                return;
            }

            string normalized = markdown.Replace("\r\n", "\n").Replace('\r', '\n');
            string[] lines = normalized.Split('\n');
            bool hasPrevious = false;

            foreach (string rawLine in lines)
            {
                string trimmed = rawLine.Trim();
                if (trimmed.Length == 0)
                {
                    if (hasPrevious && panel.Children.Count > 0)
                    {
                        panel.Children.Add(new Border { Height = 6 });
                    }
                    continue;
                }

                // Horizontal rule (--- or ***)
                if (trimmed is "---" or "***" or "___")
                {
                    panel.Children.Add(new Border
                    {
                        Height = 1,
                        Background = new SolidColorBrush(Color.FromArgb(0x22, 0xFF, 0xFF, 0xFF)),
                        Margin = new Thickness(0, 6, 0, 6)
                    });
                    hasPrevious = true;
                    continue;
                }

                // Headings (#, ##, ###)
                if (trimmed.StartsWith('#'))
                {
                    int level = 0;
                    while (level < trimmed.Length && trimmed[level] == '#')
                    {
                        level++;
                    }

                    if (level <= 6 && level < trimmed.Length && trimmed[level] == ' ')
                    {
                        string headingText = trimmed.Substring(level).Trim();
                        var heading = new TextBlock
                        {
                            FontSize = level <= 2 ? 14 : 13,
                            FontWeight = FontWeights.SemiBold,
                            Foreground = level <= 2 ? accentBrush : primaryBrush,
                            TextWrapping = TextWrapping.Wrap,
                            Margin = new Thickness(0, hasPrevious ? 10 : 0, 0, 4)
                        };
                        AppendInlines(heading.Inlines, headingText, primaryBrush, accentBrush, boldByDefault: true);
                        panel.Children.Add(heading);
                        hasPrevious = true;
                        continue;
                    }
                }

                // Unordered list item (- , * , + , • )
                if (trimmed.StartsWith("- ", StringComparison.Ordinal)
                    || trimmed.StartsWith("* ", StringComparison.Ordinal)
                    || trimmed.StartsWith("+ ", StringComparison.Ordinal)
                    || trimmed.StartsWith("• ", StringComparison.Ordinal))
                {
                    string body = trimmed.Substring(2).Trim();
                    AddListItem(panel, "•", body, primaryBrush, secondaryBrush, accentBrush);
                    hasPrevious = true;
                    continue;
                }

                // Ordered list item (1. ...)
                Match ordered = OrderedListPattern.Match(trimmed);
                if (ordered.Success)
                {
                    AddListItem(panel, $"{ordered.Groups[1].Value}.", ordered.Groups[2].Value.Trim(), primaryBrush, secondaryBrush, accentBrush);
                    hasPrevious = true;
                    continue;
                }

                // Regular paragraph
                var p = new TextBlock
                {
                    FontSize = 12.5,
                    LineHeight = 18.5,
                    Foreground = secondaryBrush,
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(0, 0, 0, 3)
                };
                AppendInlines(p.Inlines, trimmed, primaryBrush, accentBrush, boldByDefault: false);
                panel.Children.Add(p);
                hasPrevious = true;
            }
        }

        private static void AddListItem(
            StackPanel panel,
            string marker,
            string text,
            Brush primaryBrush,
            Brush secondaryBrush,
            Brush accentBrush)
        {
            var row = new Grid
            {
                Margin = new Thickness(4, 1, 0, 3)
            };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(18) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var bullet = new TextBlock
            {
                Text = marker,
                FontSize = 12.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = accentBrush,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(0, 0, 4, 0)
            };
            Grid.SetColumn(bullet, 0);

            var tb = new TextBlock
            {
                FontSize = 12.5,
                LineHeight = 18.5,
                Foreground = secondaryBrush,
                TextWrapping = TextWrapping.Wrap
            };
            AppendInlines(tb.Inlines, text, primaryBrush, accentBrush, boldByDefault: false);
            Grid.SetColumn(tb, 1);

            row.Children.Add(bullet);
            row.Children.Add(tb);
            panel.Children.Add(row);
        }

        private static void AppendInlines(
            InlineCollection inlines,
            string text,
            Brush primaryBrush,
            Brush accentBrush,
            bool boldByDefault)
        {
            int pos = 0;
            foreach (Match m in InlinePattern.Matches(text))
            {
                if (m.Index > pos)
                {
                    inlines.Add(new Run(text.Substring(pos, m.Index - pos))
                    {
                        FontWeight = boldByDefault ? FontWeights.SemiBold : FontWeights.Normal
                    });
                }

                if (m.Groups[1].Success || m.Groups[2].Success)
                {
                    string boldText = m.Groups[1].Success ? m.Groups[1].Value : m.Groups[2].Value;
                    inlines.Add(new Run(boldText)
                    {
                        FontWeight = FontWeights.SemiBold,
                        Foreground = primaryBrush
                    });
                }
                else if (m.Groups[3].Success)
                {
                    inlines.Add(new Run(m.Groups[3].Value)
                    {
                        FontFamily = new FontFamily("Consolas"),
                        Foreground = accentBrush
                    });
                }
                else if (m.Groups[4].Success)
                {
                    inlines.Add(new Run(m.Groups[4].Value)
                    {
                        Foreground = accentBrush
                    });
                }

                pos = m.Index + m.Length;
            }

            if (pos < text.Length)
            {
                inlines.Add(new Run(text.Substring(pos))
                {
                    FontWeight = boldByDefault ? FontWeights.SemiBold : FontWeights.Normal
                });
            }
        }
    }
}
