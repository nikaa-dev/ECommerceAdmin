using src.Enums;
using src.Models.Ecommerce;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace src.DTO.CategoryDto;

public class CategoryRequestDto
{
    
}
public class CategoryResponseDto
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; }
    public string? Description { get; set; }
}



public class CategoryRequestCreateDto
{


    public string Name { get; set; }

    public string? Description { get; set; }
}

public class CategoryRequestUpdateDto
{
    public Guid Id { get; set; }

    public string Name { get; set; } 

    public string? Description { get; set; }

  
}