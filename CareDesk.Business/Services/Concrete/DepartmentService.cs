
using CareDesk.Business.Common;
using CareDesk.Business.Services.Abstract;
using CareDesk.DataAccess.Repositories.Abstract;
using CareDesk.Entities.Concrete;
using Microsoft.Extensions.Caching.Memory;
using System;
using System.Collections.Generic;
using System.Text;

namespace CareDesk.Business.Services.Concrete
{
    public class DepartmentService: IDepartmentService
    {
        private const string AllDepartmentsCacheKey = "caredesk:departments:all";

        private readonly IDepartmentRepository _departmentRepository;
        private readonly IDoctorRepository _doctorRepository;
        private readonly IMemoryCache _memoryCache;

        public DepartmentService(IDepartmentRepository departmentRepository, IDoctorRepository doctorRepository, IMemoryCache memoryCache)
        {
            ArgumentNullException.ThrowIfNull(departmentRepository);
            ArgumentNullException.ThrowIfNull(doctorRepository);
            ArgumentNullException.ThrowIfNull(memoryCache);

            _departmentRepository = departmentRepository;
            _doctorRepository = doctorRepository;
            _memoryCache = memoryCache;
        }

        public async Task<IReadOnlyList<Department>> GetAllAsync(string? searchTerm = null)
        {
            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                return await _departmentRepository.GetAllAsync(searchTerm);
            }

            if (_memoryCache.TryGetValue(AllDepartmentsCacheKey, out IReadOnlyList<Department>? cachedDepartments)
                && cachedDepartments is not null)
            {
                return cachedDepartments;
            }

            var departments = await _departmentRepository.GetAllAsync();

            var cacheOptions = new MemoryCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(10),
                SlidingExpiration = TimeSpan.FromMinutes(3)
            };

            _memoryCache.Set(AllDepartmentsCacheKey, departments, cacheOptions);

            return departments;
        }

        public Task<Department?> GetByIdAsync(int id)
        {
            if (id <= 0)
            {
                return Task.FromResult<Department?>(null);
            }

            return _departmentRepository.GetByIdAsync(id);
        }

        public async Task<ServiceResult<int>> CreateAsync(Department department)
        {
            var validationError = ValidateDepartment(department);
            if (validationError is not null)
            {
                return ServiceResult<int>.Fail(validationError);
            }

            if (await _departmentRepository.ExistsByNameAsync(department.Name))
            {
                return ServiceResult<int>.Fail("Bu isimde aktif bir poliklinik zaten mevcut.");
            }

            department.CreatedAt = DateTime.UtcNow;
            department.IsActive = true;

            var newId = await _departmentRepository.CreateAsync(department);

            _memoryCache.Remove(AllDepartmentsCacheKey);

            return ServiceResult<int>.Ok(newId, "Poliklinik başarıyla oluşturuldu.");
        }

        public async Task<ServiceResult> UpdateAsync(Department department)
        {
            if (department is null || department.Id <= 0)
            {
                return ServiceResult.Fail("Geçersiz poliklinik bilgisi.");
            }

            var validationError = ValidateDepartment(department);
            if (validationError is not null)
            {
                return ServiceResult.Fail(validationError);
            }

            var existing = await _departmentRepository.GetByIdAsync(department.Id);
            if (existing is null)
            {
                return ServiceResult.Fail("Güncellenecek poliklinik bulunamadı.");
            }

            if (await _departmentRepository.ExistsByNameAsync(department.Name, excludeId: department.Id))
            {
                return ServiceResult.Fail("Bu isimde başka bir aktif poliklinik zaten mevcut.");
            }

            var updated = await _departmentRepository.UpdateAsync(department);
            if (!updated)
            {
                return ServiceResult.Fail("Poliklinik güncellenemedi.");
            }

            _memoryCache.Remove(AllDepartmentsCacheKey);

            return ServiceResult.Ok("Poliklinik başarıyla güncellendi.");
        }

        public async Task<ServiceResult> DeleteAsync(int id)
        {
            if (id <= 0)
            {
                return ServiceResult.Fail("Geçersiz poliklinik numarası.");
            }

            var doctorsInDepartment = await _doctorRepository.GetByDepartmentIdAsync(id);
            if (doctorsInDepartment.Count > 0)
            {
                return ServiceResult.Fail(
                    "Bu polikliniğe bağlı aktif doktorlar bulunduğu için silinemez. Önce doktorları başka bir polikliniğe taşıyın veya pasife alın.");
            }

            var deleted = await _departmentRepository.SoftDeleteAsync(id);
            if (!deleted)
            {
                return ServiceResult.Fail("Silinecek poliklinik bulunamadı.");
            }

            _memoryCache.Remove(AllDepartmentsCacheKey);

            return ServiceResult.Ok("Poliklinik başarıyla silindi.");
        }

        private static string? ValidateDepartment(Department? department)
        {
            if (department is null)
            {
                return "Poliklinik bilgileri boş olamaz.";
            }

            if (string.IsNullOrWhiteSpace(department.Name))
            {
                return "Poliklinik adı boş bırakılamaz.";
            }

            var trimmedName = department.Name.Trim();
            if (trimmedName.Length < 2 || trimmedName.Length > 100)
            {
                return "Poliklinik adı 2 ile 100 karakter arasında olmalıdır.";
            }

            if (department.Description is not null && department.Description.Trim().Length > 500)
            {
                return "Poliklinik açıklaması en fazla 500 karakter olabilir.";
            }

            return null;
        }
    }
}
