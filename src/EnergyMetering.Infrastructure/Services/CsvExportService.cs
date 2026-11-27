using System.Text;
using EnergyMetering.Application.Common.Interfaces;
using EnergyMetering.Domain.Entities;

namespace EnergyMetering.Infrastructure.Services;

/// <summary>
/// Stream-oriented CSV writer with RFC 4180 escaping for billing exports.
/// </summary>
public sealed class CsvExportService : ICsvExportService
{
    public byte[] ExportBilling(IEnumerable<Invoice> invoices)
    {
        using var stream = new MemoryStream();
        using (var writer = new StreamWriter(stream, new UTF8Encoding(false), leaveOpen: true))
        {
            writer.WriteLine("InvoiceNumber,MeterId,CustomerId,PeriodStart,PeriodEnd,TotalKwh,SubTotal,Tax,TotalAmount,Status");
            foreach (var invoice in invoices)
            {
                writer.WriteLine(string.Join(',',
                    Escape(invoice.InvoiceNumber),
                    Escape(invoice.MeterId),
                    Escape(invoice.CustomerId),
                    Escape(invoice.PeriodStart.ToString("O")),
                    Escape(invoice.PeriodEnd.ToString("O")),
                    invoice.TotalKwh.ToString("F4"),
                    invoice.SubTotalAmount.ToString("F4"),
                    invoice.TaxAmount.ToString("F4"),
                    invoice.TotalAmount.ToString("F4"),
                    Escape(invoice.Status.ToString())));
            }
        }

        return stream.ToArray();
    }

    private static string Escape(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        return value.IndexOfAny([',', '"', '\n', '\r']) >= 0
            ? $"\"{value.Replace("\"", "\"\"")}\""
            : value;
    }
}
