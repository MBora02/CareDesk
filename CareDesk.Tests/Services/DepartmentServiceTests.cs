using CareDesk.Business.Services.Concrete;
using CareDesk.DataAccess.Repositories.Abstract;
using CareDesk.Entities.Concrete;
using Microsoft.Extensions.Caching.Memory;
using Moq;
using System;
using System.Collections.Generic;
using System.Text;

namespace CareDesk.Tests.Services
{
    public class DepartmentServiceTests:IDisposable
    {
        private readonly Mock<IDepartmentRepository> _departmentRepoMock;
        private readonly Mock<IDoctorRepository> _doctorRepoMock;
        private readonly MemoryCache _memoryCache;
        private readonly DepartmentService _sut;

        public DepartmentServiceTests()
        {
            _departmentRepoMock = new Mock<IDepartmentRepository>();
            _doctorRepoMock = new Mock<IDoctorRepository>();
            _memoryCache = new MemoryCache(new MemoryCacheOptions());

            _sut = new DepartmentService(
                _departmentRepoMock.Object,
                _doctorRepoMock.Object,
                _memoryCache);
        }

        [Fact]
        public async Task GetAllAsync_WhenCalledTwiceWithoutSearch_ShouldHitCacheOnSecondCall()
        {
            var departments = new List<Department>
        {
            new() { Id = 1, Name = "Kardiyoloji" },
            new() { Id = 2, Name = "Dahiliye" }
        };

            _departmentRepoMock.Setup(r => r.GetAllAsync(null))
                .ReturnsAsync(departments);

            var firstCall = await _sut.GetAllAsync();
            var secondCall = await _sut.GetAllAsync();

            Assert.Equal(2, firstCall.Count);
            Assert.Equal(2, secondCall.Count);
            _departmentRepoMock.Verify(r => r.GetAllAsync(null), Times.Once);
        }

        [Fact]
        public async Task CreateAsync_WhenSuccessful_ShouldInvalidateDepartmentCache()
        {
            // Arrange
            _departmentRepoMock.Setup(r => r.GetAllAsync(null))
                .ReturnsAsync(new List<Department> { new() { Id = 1, Name = "Kardiyoloji" } });

            _departmentRepoMock.Setup(r => r.ExistsByNameAsync("Dermatoloji", null))
                .ReturnsAsync(false);

            _departmentRepoMock.Setup(r => r.CreateAsync(It.IsAny<Department>()))
                .ReturnsAsync(5);

            await _sut.GetAllAsync();
            var createResult = await _sut.CreateAsync(new Department { Name = "Dermatoloji" });
            await _sut.GetAllAsync();

            Assert.True(createResult.IsSuccess);
            _departmentRepoMock.Verify(r => r.GetAllAsync(null), Times.Exactly(2));
        }

        [Fact]
        public async Task DeleteAsync_WhenDepartmentHasActiveDoctors_ShouldFail()
        {
            _doctorRepoMock.Setup(r => r.GetByDepartmentIdAsync(1))
                .ReturnsAsync(new List<Doctor> { new() { Id = 10, DepartmentId = 1, FirstName = "Ayşe", LastName = "Yılmaz" } });

            var result = await _sut.DeleteAsync(1);

            Assert.False(result.IsSuccess);
            Assert.Contains("aktif doktorlar", result.ErrorMessage);
            _departmentRepoMock.Verify(r => r.SoftDeleteAsync(It.IsAny<int>()), Times.Never);
        }

        public void Dispose()
        {
            _memoryCache.Dispose();
        }
    }
}
