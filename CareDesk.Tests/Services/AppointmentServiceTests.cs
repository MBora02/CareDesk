using CareDesk.Business.Services.Concrete;
using CareDesk.DataAccess.Repositories.Abstract;
using CareDesk.Entities.Concrete;
using CareDesk.Entities.Enums;
using Moq;
using System;
using System.Collections.Generic;
using System.Text;

namespace CareDesk.Tests.Services
{
    public class AppointmentServiceTests
    {
        private readonly Mock<IAppointmentRepository> _appointmentRepoMock;
        private readonly Mock<IDoctorRepository> _doctorRepoMock;
        private readonly Mock<IPatientRepository> _patientRepoMock;

        private readonly AppointmentService _sut;

        public AppointmentServiceTests()
        {
            _appointmentRepoMock = new Mock<IAppointmentRepository>();
            _doctorRepoMock = new Mock<IDoctorRepository>();
            _patientRepoMock = new Mock<IPatientRepository>();

            _sut = new AppointmentService(
                _appointmentRepoMock.Object,
                _doctorRepoMock.Object,
                _patientRepoMock.Object);
        }
        [Theory]
        [InlineData(DayOfWeek.Saturday)]
        [InlineData(DayOfWeek.Sunday)]
        public async Task CreateAsync_WhenDateIsWeekend_ShouldFail(DayOfWeek weekendDay)
        {
            var appointment = new Appointment
            {
                DoctorId = 1,
                PatientId = 10,
                AppointmentDate = GetNextDayOfWeek(weekendDay),
                AppointmentTime = new TimeSpan(10, 0, 0)
            };

            var result = await _sut.CreateAsync(appointment);

            Assert.False(result.IsSuccess);
            Assert.Contains("Hafta sonu", result.ErrorMessage);
            _appointmentRepoMock.Verify(r => r.CreateAsync(It.IsAny<Appointment>()), Times.Never);
        }

        [Theory]
        [InlineData(8, 30)]  // Mesai başlamadan önce
        [InlineData(12, 0)]  // Öğle arası
        [InlineData(12, 30)] // Öğle arası
        [InlineData(17, 0)]  // Mesai bitti (son slot 16:30)
        [InlineData(10, 15)] // 30 dakikalık slot kuralına uymuyor
        public async Task CreateAsync_WhenTimeIsOutsideWorkingSlots_ShouldFail(int hour, int minute)
        {
            // Arrange
            var appointment = new Appointment
            {
                DoctorId = 1,
                PatientId = 10,
                AppointmentDate = GetNextWeekday(),
                AppointmentTime = new TimeSpan(hour, minute, 0)
            };

            // Act
            var result = await _sut.CreateAsync(appointment);

            // Assert
            Assert.False(result.IsSuccess);
            Assert.Contains("mesai saat dilimlerinden", result.ErrorMessage);
            _appointmentRepoMock.Verify(r => r.CreateAsync(It.IsAny<Appointment>()), Times.Never);
        }

        [Fact]
        public async Task CreateAsync_WhenDateIsInThePast_ShouldFail()
        {
            var appointment = new Appointment
            {
                DoctorId = 1,
                PatientId = 10,
                AppointmentDate = GetPreviousWeekday(),
                AppointmentTime = new TimeSpan(10, 0, 0)
            };

            var result = await _sut.CreateAsync(appointment);

            // Assert
            Assert.False(result.IsSuccess);
            Assert.Contains("Geçmiş bir tarih", result.ErrorMessage);
            _appointmentRepoMock.Verify(r => r.CreateAsync(It.IsAny<Appointment>()), Times.Never);
        }

        [Fact]
        public async Task CreateAsync_WhenDoctorHasConflict_ShouldFail()
        {
            var targetDate = GetNextWeekday();
            var targetTime = new TimeSpan(10, 0, 0);

            _doctorRepoMock.Setup(r => r.GetByIdAsync(1))
                .ReturnsAsync(new Doctor { Id = 1, FirstName = "Ayşe", LastName = "Yılmaz" });

            _patientRepoMock.Setup(r => r.GetByIdAsync(10))
                .ReturnsAsync(new Patient { Id = 10, FirstName = "Ali", LastName = "Öztürk" });

            _appointmentRepoMock
                .Setup(r => r.HasConflictAsync(1, targetDate, targetTime, null))
                .ReturnsAsync(true);

            var appointment = new Appointment
            {
                DoctorId = 1,
                PatientId = 10,
                AppointmentDate = targetDate,
                AppointmentTime = targetTime
            };

            var result = await _sut.CreateAsync(appointment);

            Assert.False(result.IsSuccess);
            Assert.Contains("başka bir aktif randevusu", result.ErrorMessage);
            _appointmentRepoMock.Verify(r => r.CreateAsync(It.IsAny<Appointment>()), Times.Never);
        }

        [Fact]
        public async Task CreateAsync_WhenAllRulesPass_ShouldSucceedAndReturnNewId()
        {
            // Arrange
            var targetDate = GetNextWeekday();
            var targetTime = new TimeSpan(14, 30, 0);

            _doctorRepoMock.Setup(r => r.GetByIdAsync(1))
                .ReturnsAsync(new Doctor { Id = 1, FirstName = "Ayşe", LastName = "Yılmaz" });

            _patientRepoMock.Setup(r => r.GetByIdAsync(10))
                .ReturnsAsync(new Patient { Id = 10, FirstName = "Ali", LastName = "Öztürk" });

            _appointmentRepoMock
                .Setup(r => r.HasConflictAsync(1, targetDate, targetTime, null))
                .ReturnsAsync(false);

            _appointmentRepoMock
                .Setup(r => r.CreateAsync(It.IsAny<Appointment>()))
                .ReturnsAsync(42);

            var appointment = new Appointment
            {
                DoctorId = 1,
                PatientId = 10,
                AppointmentDate = targetDate,
                AppointmentTime = targetTime,
                Complaint = "Kontrol muayenesi"
            };

            var result = await _sut.CreateAsync(appointment);

            Assert.True(result.IsSuccess);
            Assert.Equal(42, result.Data);
            _appointmentRepoMock.Verify(r => r.CreateAsync(It.IsAny<Appointment>()), Times.Once);
        }

        [Fact]
        public async Task GetAvailableSlotsAsync_ShouldExcludeBookedSlots()
        {
            var targetDate = GetNextWeekday();
            var bookedTimes = new List<TimeSpan>
        {
            new(9, 0, 0),
            new(10, 30, 0),
            new(14, 0, 0)
        };

            _appointmentRepoMock
                .Setup(r => r.GetBookedTimesAsync(1, targetDate))
                .ReturnsAsync(bookedTimes);

            var availableSlots = await _sut.GetAvailableSlotsAsync(1, targetDate);

            Assert.Equal(AppointmentService.AllWorkingSlots.Count - 3, availableSlots.Count);
            Assert.DoesNotContain(new TimeSpan(9, 0, 0), availableSlots);
            Assert.DoesNotContain(new TimeSpan(10, 30, 0), availableSlots);
            Assert.DoesNotContain(new TimeSpan(14, 0, 0), availableSlots);
            Assert.Contains(new TimeSpan(9, 30, 0), availableSlots);
        }

        [Fact]
        public async Task CancelAsync_WhenAppointmentIsCompleted_ShouldFail()
        {
            // Arrange
            _appointmentRepoMock.Setup(r => r.GetByIdAsync(5))
                .ReturnsAsync(new Appointment { Id = 5, Status = AppointmentStatus.Completed });

            // Act
            var result = await _sut.CancelAsync(5);

            // Assert
            Assert.False(result.IsSuccess);
            Assert.Contains("Tamamlanmış", result.ErrorMessage);
            _appointmentRepoMock.Verify(
                r => r.UpdateStatusAsync(It.IsAny<int>(), It.IsAny<AppointmentStatus>()),
                Times.Never);
        }
        private static DateTime GetNextWeekday()
        {
            var date = DateTime.Today.AddDays(1);
            while (date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
            {
                date = date.AddDays(1);
            }

            return date;
        }
        private static DateTime GetPreviousWeekday()
        {
            var date = DateTime.Today.AddDays(-1);
            while (date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
            {
                date = date.AddDays(-1);
            }

            return date;
        }
        private static DateTime GetNextDayOfWeek(DayOfWeek targetDay)
        {
            var date = DateTime.Today.AddDays(1);
            while (date.DayOfWeek != targetDay)
            {
                date = date.AddDays(1);
            }

            return date;
        }
    }
}
