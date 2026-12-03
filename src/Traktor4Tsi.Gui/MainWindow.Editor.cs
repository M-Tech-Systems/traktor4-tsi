using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Traktor4Tsi.Core;
using Traktor4Tsi.Core.Format;

namespace Traktor4Tsi.Gui;

/// <summary>
/// The Mapping Editor tab: load a .tsi file, pick or create one mapping,
/// edit every field Traktor's own Controller Manager exposes, then save.
/// Kept as a separate partial-class file from MainWindow.axaml.cs purely
/// for readability -- same window, same generated fields.
/// </summary>
public partial class MainWindow
{
    private TsiDocument? _editorDoc;
    private Device? _editorDevice;
    private Mapping? _editorSelectedMapping;
    private CommandCatalog? _editorCatalog;

    private static readonly string[] NoteNames = BuildNoteNames();

    // Sharp-note naming (e.g. "C#5") is assumed here, not yet confirmed
    // against a real file -- natural notes like "C5" are confirmed (used by
    // make-test-mapping, round-trip tested). See docs/COMPATIBILITY.md.
    private static string[] BuildNoteNames()
    {
        string[] names = { "C", "C#", "D", "D#", "E", "F", "F#", "G", "G#", "A", "A#", "B" };
        var result = new string[128];
        for (int n = 0; n < 128; n++)
            result[n] = $"{names[n % 12]}{(n / 12) - 1}";
        return result;
    }

    private void InitEditorTab()
    {
        ControllerTypeCombo.ItemsSource = Enum.GetValues<MappingControllerType>();
        InteractionModeCombo.ItemsSource = Enum.GetValues<MappingInteractionMode>();
        DeckCombo.ItemsSource = Enum.GetValues<MappingTargetDeck>();
        ResolutionCombo.ItemsSource = DistinctByValue(Enum.GetValues<MappingResolution>());
        TypeCombo.ItemsSource = Enum.GetValues<MappingType>();
        MidiKindCombo.ItemsSource = new[] { "CC", "Note" };
        NoteNameCombo.ItemsSource = NoteNames;

        OnNewMapping(null, null!);
        UpdateMidiNotePreview();

        // Load the catalog as soon as a path is available -- command search
        // must not silently depend on the unrelated "Load" (mapping file)
        // button having been clicked first.
        LoadCatalogForEditor();
    }

    private static List<MappingResolution> DistinctByValue(MappingResolution[] values)
    {
        var seen = new HashSet<int>();
        var result = new List<MappingResolution>();
        foreach (var v in values)
            if (seen.Add((int)v)) result.Add(v);
        return result;
    }

    private void LoadCatalogForEditor()
    {
        try
        {
            string path = CatalogPathBox.Text ?? "";
            if (File.Exists(path))
                _editorCatalog = CommandCatalog.LoadFile(path);
        }
        catch
        {
            // The catalog is a convenience for command search here, not required for hand-editing.
            _editorCatalog = null;
        }
    }

    private async void OnBrowseEditorFile(object? sender, RoutedEventArgs e)
    {
        var file = await OpenTsiFileAsync();
        if (file is not null)
            EditorFilePathBox.Text = file.Path.LocalPath;
    }

    private void OnLoadEditorFile(object? sender, RoutedEventArgs e)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(EditorFilePathBox.Text))
            {
                EditorStatusText.Text = "Pick a file first.";
                return;
            }

            LoadCatalogForEditor();
            _editorDoc = TsiDocument.LoadFile(EditorFilePathBox.Text);
            _editorDevice = _editorDoc.Mappings.Devices.List.FirstOrDefault();
            if (_editorDevice is null)
            {
                EditorStatusText.Text = "File has no devices.";
                return;
            }

            RefreshMappingsList();
            EditorStatusText.Text =
                $"Loaded {_editorDevice.Data.Mappings.List.Mappings.Count} mappings from '{_editorDevice.Name}'. " +
                (_editorCatalog is null ? "No catalog loaded (set one on the Quick Actions tab to enable command search)." : $"Catalog: {_editorCatalog.Commands.Count} commands.");
        }
        catch (Exception ex)
        {
            EditorStatusText.Text = $"ERROR: {ex.GetType().Name}: {ex.Message}";
        }
    }

    private void OnSaveEditorFile(object? sender, RoutedEventArgs e)
    {
        if (_editorDoc is null)
        {
            EditorStatusText.Text = "Nothing loaded to save -- Load a file first.";
            return;
        }
        if (string.IsNullOrWhiteSpace(EditorFilePathBox.Text))
        {
            EditorStatusText.Text = "No file path set -- Load or Browse to a path first.";
            return;
        }
        try
        {
            _editorDoc.Save(EditorFilePathBox.Text);
            EditorStatusText.Text = $"Saved {EditorFilePathBox.Text}.";
        }
        catch (Exception ex)
        {
            EditorStatusText.Text = $"ERROR saving: {ex.GetType().Name}: {ex.Message}";
        }
    }

    private void RefreshMappingsList()
    {
        if (_editorDevice is null) { MappingsListBox.ItemsSource = null; return; }

        var items = _editorDevice.Data.Mappings.List.Mappings.Select(m =>
        {
            var binding = _editorDevice.Data.Mappings.MidiBindings.Bindings
                .FirstOrDefault(b => b.BindingId == m.MidiNoteBindingId);
            string name = _editorCatalog?.Commands.FirstOrDefault(c => c.Id == m.TraktorControlId)?.Name
                ?? $"Control {m.TraktorControlId}";
            return $"[{m.Type}] {name} \u2014 {binding?.MidiNote} \u2014 \"{m.Settings.Comment}\"";
        }).ToList();

        MappingsListBox.ItemsSource = items;
    }

    private void OnMappingSelected(object? sender, SelectionChangedEventArgs e)
    {
        if (_editorDevice is null || MappingsListBox.SelectedIndex < 0) return;
        var mapping = _editorDevice.Data.Mappings.List.Mappings[MappingsListBox.SelectedIndex];
        PopulateFormFromMapping(mapping);
    }

    private void PopulateFormFromMapping(Mapping mapping)
    {
        _editorSelectedMapping = mapping;
        var binding = _editorDevice!.Data.Mappings.MidiBindings.Bindings
            .FirstOrDefault(b => b.BindingId == mapping.MidiNoteBindingId);

        ControlIdBox.Value = mapping.TraktorControlId;
        TypeCombo.SelectedItem = mapping.Type;
        ParseMidiNoteIntoForm(binding?.MidiNote ?? "Ch01.CC.000");

        var s = mapping.Settings;
        ControllerTypeCombo.SelectedItem = s.ControllerType;
        InteractionModeCombo.SelectedItem = s.InteractionMode;
        DeckCombo.SelectedItem = s.Deck;
        AutoRepeatCheck.IsChecked = s.AutoRepeat;
        InvertCheck.IsChecked = s.Invert;
        SoftTakeoverCheck.IsChecked = s.SoftTakeover;
        RotarySensitivityBox.Value = (decimal)s.RotarySensitivity;
        RotaryAccelerationBox.Value = (decimal)s.RotaryAcceleration;
        SetValueToBox.Value = (decimal)s.SetValueTo;
        CommentBox.Text = s.Comment;
        ModifierOneIdBox.Value = s.ModifierOneId;
        ModifierOneValueBox.Value = s.ModifierOneValue;
        ModifierTwoIdBox.Value = s.ModifierTwoId;
        ModifierTwoValueBox.Value = s.ModifierTwoValue;
        LedMinControllerRangeBox.Value = (decimal)s.LedMinControllerRange;
        LedMaxControllerRangeBox.Value = (decimal)s.LedMaxControllerRange;
        LedMinMidiRangeBox.Value = s.LedMinMidiRange;
        LedMaxMidiRangeBox.Value = s.LedMaxMidiRange;
        LedInvertCheck.IsChecked = s.LedInvert != 0;
        LedBlendBox.Value = s.LedBlend;
        ResolutionCombo.SelectedItem = s.Resolution;

        EditorStatusText.Text = "Editing existing mapping. Change fields, then Add / Update Mapping, then Save File.";
    }

    private void ParseMidiNoteIntoForm(string midiNote)
    {
        var parts = midiNote.Split('.');
        int channel = 1;
        if (parts.Length >= 1 && parts[0].StartsWith("Ch") && int.TryParse(parts[0][2..], out int ch))
            channel = ch;
        ChannelBox.Value = channel;

        if (parts.Length >= 3 && parts[1] == "CC" && int.TryParse(parts[2], out int cc))
        {
            MidiKindCombo.SelectedItem = "CC";
            CcNumberBox.Value = cc;
        }
        else if (parts.Length >= 3 && parts[1] == "Note")
        {
            MidiKindCombo.SelectedItem = "Note";
            int idx = Array.IndexOf(NoteNames, parts[2]);
            NoteNameCombo.SelectedIndex = idx >= 0 ? idx : -1;
        }
        UpdateMidiNotePreview();
    }

    private void OnMidiKindChanged(object? sender, SelectionChangedEventArgs e)
    {
        bool isCc = (MidiKindCombo.SelectedItem as string) == "CC";
        CcNumberRow.IsVisible = isCc;
        NoteNameRow.IsVisible = !isCc;
        UpdateMidiNotePreview();
    }

    private void OnMidiFieldChanged(object? sender, NumericUpDownValueChangedEventArgs e) => UpdateMidiNotePreview();

    private void OnMidiFieldComboChanged(object? sender, SelectionChangedEventArgs e) => UpdateMidiNotePreview();

    private string ComposeMidiNote()
    {
        int channel = (int)(ChannelBox.Value ?? 1);
        string kind = MidiKindCombo.SelectedItem as string ?? "CC";
        if (kind == "CC")
        {
            int cc = (int)(CcNumberBox.Value ?? 0);
            return $"Ch{channel:D2}.CC.{cc:D3}";
        }

        string note = NoteNameCombo.SelectedItem as string ?? "C5";
        return $"Ch{channel:D2}.Note.{note}";
    }

    private void UpdateMidiNotePreview()
    {
        MidiNotePreviewText.Text = $"MIDI binding: {ComposeMidiNote()}";
    }

    private void OnCatalogPathChanged(object? sender, TextChangedEventArgs e)
    {
        LoadCatalogForEditor();
        OnCommandSearchChanged(sender, e);
    }

    private void OnCommandSearchChanged(object? sender, TextChangedEventArgs e)
    {
        if (_editorCatalog is null)
        {
            // Don't fail silently -- an empty catalog path or a bad file is a
            // real reason to see zero results, not a mystery.
            CommandResultsList.ItemsSource = new[] { "(no catalog loaded -- set a valid path on the Quick Actions tab)" };
            return;
        }
        string query = CommandSearchBox.Text ?? "";
        if (string.IsNullOrWhiteSpace(query)) { CommandResultsList.ItemsSource = null; return; }

        var matches = _editorCatalog.Commands
            .Where(c => c.Name.Contains(query, StringComparison.OrdinalIgnoreCase)
                     || c.Section.Contains(query, StringComparison.OrdinalIgnoreCase))
            .Take(50)
            .Select(c => $"{c.Name} ({c.Section}) [id {c.Id}]")
            .ToList();
        CommandResultsList.ItemsSource = matches;
    }

    private void OnCommandSelected(object? sender, SelectionChangedEventArgs e)
    {
        if (_editorCatalog is null || CommandResultsList.SelectedItem is not string s) return;
        var match = Regex.Match(s, @"\[id (\d+)\]");
        if (!match.Success || !int.TryParse(match.Groups[1].Value, out int id)) return;

        ControlIdBox.Value = id;
        var cmd = _editorCatalog.Commands.FirstOrDefault(c => c.Id == id);
        if (cmd is not null)
            TypeCombo.SelectedItem = cmd.HasIn ? MappingType.In : MappingType.Out;
    }

    private void OnNewMapping(object? sender, RoutedEventArgs e)
    {
        _editorSelectedMapping = null;
        MappingsListBox.SelectedIndex = -1;
        CommandSearchBox.Text = "";
        CommandResultsList.ItemsSource = null;

        ControlIdBox.Value = 0;
        TypeCombo.SelectedItem = MappingType.In;
        ChannelBox.Value = 1;
        MidiKindCombo.SelectedItem = "CC";
        CcNumberBox.Value = 0;
        NoteNameCombo.SelectedIndex = -1;

        ControllerTypeCombo.SelectedItem = MappingControllerType.Button;
        InteractionModeCombo.SelectedItem = MappingInteractionMode.Trigger;
        DeckCombo.SelectedItem = MappingTargetDeck.AorFx1orRemixDeck1Slot1OrGlobal;
        ResolutionCombo.SelectedItem = MappingResolution.Coarse;

        AutoRepeatCheck.IsChecked = false;
        InvertCheck.IsChecked = false;
        SoftTakeoverCheck.IsChecked = false;

        RotarySensitivityBox.Value = 5;
        RotaryAccelerationBox.Value = 0;
        SetValueToBox.Value = 0;

        ModifierOneIdBox.Value = 0;
        ModifierOneValueBox.Value = 0;
        ModifierTwoIdBox.Value = 0;
        ModifierTwoValueBox.Value = 0;

        LedMinControllerRangeBox.Value = 0;
        LedMaxControllerRangeBox.Value = 1;
        LedMinMidiRangeBox.Value = 0;
        LedMaxMidiRangeBox.Value = 127;
        LedInvertCheck.IsChecked = false;
        LedBlendBox.Value = 1;

        CommentBox.Text = "";
        UpdateMidiNotePreview();

        if (sender is not null) // not the constructor-time call
            EditorStatusText.Text = "New mapping -- fill in fields and click Add / Update Mapping.";
    }

    private void OnDeleteMapping(object? sender, RoutedEventArgs e)
    {
        if (_editorDevice is null || MappingsListBox.SelectedIndex < 0)
        {
            EditorStatusText.Text = "Select a mapping to delete first.";
            return;
        }

        var mapping = _editorDevice.Data.Mappings.List.Mappings[MappingsListBox.SelectedIndex];
        var binding = _editorDevice.Data.Mappings.MidiBindings.Bindings
            .FirstOrDefault(b => b.BindingId == mapping.MidiNoteBindingId);

        _editorDevice.Data.Mappings.List.Mappings.Remove(mapping);
        if (binding is not null)
            _editorDevice.Data.Mappings.MidiBindings.Bindings.Remove(binding);

        _editorSelectedMapping = null;
        RefreshMappingsList();
        EditorStatusText.Text = "Deleted. Click Save File to write it out.";
    }

    private void OnUpsertMapping(object? sender, RoutedEventArgs e)
    {
        if (_editorDevice is null)
        {
            EditorStatusText.Text = "Load a file first.";
            return;
        }

        try
        {
            int controlId = (int)(ControlIdBox.Value ?? 0);
            var type = (MappingType)(TypeCombo.SelectedItem ?? MappingType.In);
            string midiNote = ComposeMidiNote();

            bool defExists = _editorDevice.Data.MidiDefinitions.In.Definitions.Any(d => d.MidiNote == midiNote)
                           || _editorDevice.Data.MidiDefinitions.Out.Definitions.Any(d => d.MidiNote == midiNote);
            if (!defExists)
            {
                EditorStatusText.Text =
                    $"'{midiNote}' has no MidiDefinition in this file's Generic MIDI template -- pick a different channel/number.";
                return;
            }

            string settingsFrameId = _editorDevice.Data.Mappings.List.Mappings.FirstOrDefault()?.Settings.FrameId
                ?? throw new InvalidOperationException("File has no existing mappings to copy a frame id from.");

            var newSettings = new MappingSettings(
                settingsFrameId,
                (MappingControllerType)(ControllerTypeCombo.SelectedItem ?? MappingControllerType.Button),
                (MappingInteractionMode)(InteractionModeCombo.SelectedItem ?? MappingInteractionMode.Trigger),
                (MappingTargetDeck)(DeckCombo.SelectedItem ?? MappingTargetDeck.AorFx1orRemixDeck1Slot1OrGlobal),
                comment: CommentBox.Text ?? "",
                rotarySensitivity: (float)(RotarySensitivityBox.Value ?? 5m),
                rotaryAcceleration: (float)(RotaryAccelerationBox.Value ?? 0m),
                setValueTo: (float)(SetValueToBox.Value ?? 0m),
                ledMinControllerRange: (float)(LedMinControllerRangeBox.Value ?? 0m),
                ledMaxControllerRange: (float)(LedMaxControllerRangeBox.Value ?? 1m),
                ledMinMidiRange: (int)(LedMinMidiRangeBox.Value ?? 0m),
                ledMaxMidiRange: (int)(LedMaxMidiRangeBox.Value ?? 127m),
                ledBlend: (int)(LedBlendBox.Value ?? 1m),
                resolution: (MappingResolution)(ResolutionCombo.SelectedItem ?? MappingResolution.Coarse));

            newSettings.AutoRepeat = AutoRepeatCheck.IsChecked == true;
            newSettings.Invert = InvertCheck.IsChecked == true;
            newSettings.SoftTakeover = SoftTakeoverCheck.IsChecked == true;
            newSettings.ModifierOneId = (int)(ModifierOneIdBox.Value ?? 0m);
            newSettings.ModifierOneValue = (int)(ModifierOneValueBox.Value ?? 0m);
            newSettings.ModifierTwoId = (int)(ModifierTwoIdBox.Value ?? 0m);
            newSettings.ModifierTwoValue = (int)(ModifierTwoValueBox.Value ?? 0m);
            newSettings.LedInvert = LedInvertCheck.IsChecked == true ? 1 : 0;

            if (_editorSelectedMapping is not null)
            {
                var binding = _editorDevice.Data.Mappings.MidiBindings.Bindings
                    .First(b => b.BindingId == _editorSelectedMapping.MidiNoteBindingId);
                binding.MidiNote = midiNote;
                _editorSelectedMapping.TraktorControlId = controlId;
                _editorSelectedMapping.Type = type;
                CopySettingsInto(_editorSelectedMapping.Settings, newSettings);
                EditorStatusText.Text = "Updated existing mapping. Click Save File to write it out.";
            }
            else
            {
                int newBindingId = _editorDevice.Data.Mappings.MidiBindings.Bindings.Count > 0
                    ? _editorDevice.Data.Mappings.MidiBindings.Bindings.Max(b => b.BindingId) + 2
                    : 1;
                string bindingFrameId = _editorDevice.Data.Mappings.MidiBindings.Bindings.FirstOrDefault()?.FrameId
                    ?? throw new InvalidOperationException("File has no existing bindings to copy a frame id from.");
                string mappingFrameId = _editorDevice.Data.Mappings.List.Mappings.FirstOrDefault()?.FrameId
                    ?? throw new InvalidOperationException("File has no existing mappings to copy a frame id from.");

                var newBinding = new MidiNoteBinding(bindingFrameId, newBindingId, midiNote);
                var newMapping = new Mapping(mappingFrameId, newBindingId, type, controlId, newSettings);

                _editorDevice.Data.Mappings.MidiBindings.Bindings.Add(newBinding);
                _editorDevice.Data.Mappings.List.Mappings.Add(newMapping);
                EditorStatusText.Text = "Added new mapping. Click Save File to write it out.";
            }

            RefreshMappingsList();
        }
        catch (Exception ex)
        {
            EditorStatusText.Text = $"ERROR: {ex.GetType().Name}: {ex.Message}";
        }
    }

    /// <summary>
    /// Copies everything except the still-unlabelled Unknown* fields, which
    /// are left as originally read on an existing mapping rather than
    /// overwritten with constructor defaults -- safer when editing a real
    /// mapping we didn't create from scratch.
    /// </summary>
    private static void CopySettingsInto(MappingSettings target, MappingSettings source)
    {
        target.ControllerType = source.ControllerType;
        target.InteractionMode = source.InteractionMode;
        target.Deck = source.Deck;
        target.AutoRepeat = source.AutoRepeat;
        target.Invert = source.Invert;
        target.SoftTakeover = source.SoftTakeover;
        target.RotarySensitivity = source.RotarySensitivity;
        target.RotaryAcceleration = source.RotaryAcceleration;
        target.SetValueTo = source.SetValueTo;
        target.Comment = source.Comment;
        target.ModifierOneId = source.ModifierOneId;
        target.ModifierOneValue = source.ModifierOneValue;
        target.ModifierTwoId = source.ModifierTwoId;
        target.ModifierTwoValue = source.ModifierTwoValue;
        target.LedMinControllerRange = source.LedMinControllerRange;
        target.LedMaxControllerRange = source.LedMaxControllerRange;
        target.LedMinMidiRange = source.LedMinMidiRange;
        target.LedMaxMidiRange = source.LedMaxMidiRange;
        target.LedInvert = source.LedInvert;
        target.LedBlend = source.LedBlend;
        target.Resolution = source.Resolution;
    }
}
