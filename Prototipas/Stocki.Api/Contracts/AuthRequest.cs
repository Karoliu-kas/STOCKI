using System.ComponentModel.DataAnnotations;

namespace Stocki.Api.Contracts;

public sealed record AuthRequest(
    [Required(ErrorMessage = "Įveskite vartotojo vardą.")]
    [StringLength(32, MinimumLength = 3, ErrorMessage = "Vartotojo vardas turi būti nuo 3 iki 32 simbolių.")]
    string Username,

    [Required(ErrorMessage = "Įveskite slaptažodį.")]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "Slaptažodis turi būti bent 6 simbolių.")]
    string Password);
