using src.DTO.CategoryDto;
using src.DTO.ProductDto;

namespace src.Services.CategoriesService;

public interface ICategoryService
{
    Task<List<CategoryResponseDto>> GetCategoryListingAsync();

    Task<bool> UpdateCategoryData(CategoryRequestUpdateDto request);

    Task<bool> CreateCategoryData(CategoryRequestCreateDto request);

    Task<bool> DeleteCategoryData(Guid id);



}