using System.ComponentModel.DataAnnotations;

namespace StudioManagement.DTOs;

// Seçim listeleriyle eğitmen ücreti için API’nin aldığı ve gönderdiği alanları tanımlar.
public record LookupDto(int Id, string Name);
public record TrainerFeeDto(int TrainerId, decimal HourlyFee, string Currency);
public record TrainerDto(int Id, string Name, decimal HourlyFee);

// Salon ve ders türü ekleme/güncelleme gövdesi: yalnızca ad alanı vardır.
public class NameRequest
{
    [Required(ErrorMessage = "Ad zorunludur.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Ad 2-100 karakter olmalıdır.")]
    public string Name { get; set; } = "";
}

// Eğitmen ekleme/güncelleme gövdesi: ad ve saatlik ücret birlikte gönderilir.
public class TrainerRequest
{
    [Required(ErrorMessage = "Eğitmen adı zorunludur.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Eğitmen adı 2-100 karakter olmalıdır.")]
    public string Name { get; set; } = "";

    [Required(ErrorMessage = "Saatlik ücret zorunludur.")]
    [Range(typeof(decimal), "0", "1000000", ErrorMessage = "Ücret 0 ile 1000000 arasında olmalıdır.")]
    public decimal? HourlyFee { get; set; }
}

public class TrainerFeeRequest
{
    [Required(ErrorMessage = "Saatlik ücret zorunludur.")]
    [Range(typeof(decimal), "0", "1000000", ErrorMessage = "Ücret 0 ile 1000000 arasında olmalıdır.")]
    public decimal? HourlyFee { get; set; }
}
