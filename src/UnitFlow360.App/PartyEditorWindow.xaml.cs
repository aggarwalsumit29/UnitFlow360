using System.Windows;
using UnitFlow360.Core.Entities;
using UnitFlow360.Infrastructure.Services;

namespace UnitFlow360.App;

public partial class PartyEditorWindow : Window
{
    private readonly PartySupplierMasterService _service = new();
    private readonly Party? _party;

    public PartyEditorWindow(Party? party = null)
    {
        InitializeComponent();
        _party = party;
        if (party is null) return;
        Heading.Text = "Edit Customer / Party";
        CodeBox.Text = party.Code;
        NameBox.Text = party.Name;
        ContactBox.Text = party.ContactPerson ?? "";
        PhoneBox.Text = party.Phone ?? "";
        EmailBox.Text = party.Email ?? "";
        GstBox.Text = party.GstNumber ?? "";
        DiscountBox.Text = party.DefaultDiscountPercent.ToString("0.##");
        TransporterBox.Text = party.TransporterName ?? "";
        PriceListBox.Text = party.PriceListName ?? "";
        BillingBox.Text = party.BillingAddress ?? "";
        ActiveCheck.IsChecked = party.IsActive;
    }

    private void ManagePriceLists_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var window = new PriceListEditorWindow(PriceListBox.Text) { Owner = this };
            if (window.ShowDialog() == true && !string.IsNullOrWhiteSpace(window.SelectedPriceListName))
                PriceListBox.Text = window.SelectedPriceListName;
        }
        catch (Exception ex)
        {
            App.ShowRecoverableError(ex,
                "Manage Price Lists could not be opened. Your customer details have not been changed.");
        }
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        if (!decimal.TryParse(DiscountBox.Text, out var discount))
        {
            MessageBox.Show("Enter a valid discount percentage.", "Validation",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var party = new Party
        {
            Id = _party?.Id ?? 0, Code = CodeBox.Text, Name = NameBox.Text,
            ContactPerson = ContactBox.Text, Phone = PhoneBox.Text, Email = EmailBox.Text,
            GstNumber = GstBox.Text, DefaultDiscountPercent = discount,
            TransporterName = TransporterBox.Text, PriceListName = PriceListBox.Text,
            BillingAddress = BillingBox.Text, ShippingAddress = _party?.ShippingAddress,
            IsActive = ActiveCheck.IsChecked == true
        };

        try
        {
            _service.SaveParty(party);
            DialogResult = true;
        }
        catch (Exception ex)
        {
            App.ShowRecoverableError(ex, "Unable to save customer / party. Your changes are still on this form.");
        }
    }
}