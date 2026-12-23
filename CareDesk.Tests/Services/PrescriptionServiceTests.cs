using CareDesk.Business.Services.Concrete;
using CareDesk.DataAccess.Repositories.Abstract;
using CareDesk.DataAccess.UnitOfWork;
using CareDesk.Entities.Concrete;
using CareDesk.Entities.Enums;
using Moq;
using System;
using System.Collections.Generic;
using System.Text;

namespace CareDesk.Tests.Services
{
    public class PrescriptionServiceTests
    {
        private readonly Mock<IPrescriptionRepository> _prescriptionRepoMock;
        private readonly Mock<IAppointmentRepository> _appointmentRepoMock;
        private readonly Mock<IUnitOfWork> _unitOfWorkMock;
        private readonly PrescriptionService _sut;

        public PrescriptionServiceTests()
        {
            _prescriptionRepoMock = new Mock<IPrescriptionRepository>();
            _appointmentRepoMock = new Mock<IAppointmentRepository>();
            _unitOfWorkMock = new Mock<IUnitOfWork>();

            _sut = new PrescriptionService(
                _prescriptionRepoMock.Object,
                _appointmentRepoMock.Object,
                _unitOfWorkMock.Object);
        }

        [Theory]
        [InlineData(AppointmentStatus.Scheduled)]
        [InlineData(AppointmentStatus.Cancelled)]
        [InlineData(AppointmentStatus.NoShow)]
        public async Task CreateAsync_WhenAppointmentIsNotCompleted_ShouldFail(AppointmentStatus status)
        {
            // Arrange
            _appointmentRepoMock.Setup(r => r.GetByIdAsync(100))
                .ReturnsAsync(new Appointment { Id = 100, DoctorId = 1, Status = status });

            var prescription = CreateValidPrescription(appointmentId: 100);

            // Act
            var result = await _sut.CreateAsync(prescription, actingDoctorId: 1);

            // Assert
            Assert.False(result.IsSuccess);
            Assert.Contains("tamamlanmış", result.ErrorMessage);
            _prescriptionRepoMock.Verify(r => r.CreateAsync(It.IsAny<Prescription>()), Times.Never);
        }

        [Fact]
        public async Task CreateAsync_WhenDoctorDoesNotOwnAppointment_ShouldFail()
        {
            _appointmentRepoMock.Setup(r => r.GetByIdAsync(100))
                .ReturnsAsync(new Appointment { Id = 100, DoctorId = 1, Status = AppointmentStatus.Completed });

            var prescription = CreateValidPrescription(appointmentId: 100);

            // Act
            var result = await _sut.CreateAsync(prescription, actingDoctorId: 2);

            // Assert
            Assert.False(result.IsSuccess);
            Assert.Contains("kendi randevunuz", result.ErrorMessage);
            _prescriptionRepoMock.Verify(r => r.CreateAsync(It.IsAny<Prescription>()), Times.Never);
        }

        [Fact]
        public async Task CreateAsync_WhenPrescriptionAlreadyExists_ShouldFail()
        {
            // Arrange
            _appointmentRepoMock.Setup(r => r.GetByIdAsync(100))
                .ReturnsAsync(new Appointment { Id = 100, DoctorId = 1, Status = AppointmentStatus.Completed });

            _prescriptionRepoMock.Setup(r => r.ExistsByAppointmentIdAsync(100))
                .ReturnsAsync(true);

            var prescription = CreateValidPrescription(appointmentId: 100);

            // Act
            var result = await _sut.CreateAsync(prescription, actingDoctorId: 1);

            // Assert
            Assert.False(result.IsSuccess);
            Assert.Contains("zaten bir reçete", result.ErrorMessage);
            _prescriptionRepoMock.Verify(r => r.CreateAsync(It.IsAny<Prescription>()), Times.Never);
        }

        [Fact]
        public async Task CompleteAppointmentAndCreatePrescriptionAsync_WhenValid_ShouldCommitTransaction()
        {
            // Arrange
            _appointmentRepoMock.Setup(r => r.GetByIdAsync(100))
                .ReturnsAsync(new Appointment { Id = 100, DoctorId = 1, Status = AppointmentStatus.Scheduled });

            _prescriptionRepoMock.Setup(r => r.ExistsByAppointmentIdAsync(100))
                .ReturnsAsync(false);

            _appointmentRepoMock.Setup(r => r.UpdateStatusAsync(100, AppointmentStatus.Completed))
                .ReturnsAsync(true);

            _prescriptionRepoMock.Setup(r => r.CreateAsync(It.IsAny<Prescription>()))
                .ReturnsAsync(77);

            var prescription = CreateValidPrescription(appointmentId: 100);

            var result = await _sut.CompleteAppointmentAndCreatePrescriptionAsync(prescription, actingDoctorId: 1);

            Assert.True(result.IsSuccess);
            Assert.Equal(77, result.Data);
            _unitOfWorkMock.Verify(u => u.BeginTransaction(), Times.Once);
            _appointmentRepoMock.Verify(r => r.UpdateStatusAsync(100, AppointmentStatus.Completed), Times.Once);
            _prescriptionRepoMock.Verify(r => r.CreateAsync(It.IsAny<Prescription>()), Times.Once);
            _unitOfWorkMock.Verify(u => u.Commit(), Times.Once);
            _unitOfWorkMock.Verify(u => u.Rollback(), Times.Never);
        }

        [Fact]
        public async Task CompleteAppointmentAndCreatePrescriptionAsync_WhenCreateThrows_ShouldRollbackTransaction()
        {
            _appointmentRepoMock.Setup(r => r.GetByIdAsync(100))
                .ReturnsAsync(new Appointment { Id = 100, DoctorId = 1, Status = AppointmentStatus.Scheduled });

            _prescriptionRepoMock.Setup(r => r.ExistsByAppointmentIdAsync(100))
                .ReturnsAsync(false);

            _prescriptionRepoMock.Setup(r => r.CreateAsync(It.IsAny<Prescription>()))
                .ThrowsAsync(new InvalidOperationException("Simüle edilmiş veritabanı kesintisi"));

            var prescription = CreateValidPrescription(appointmentId: 100);

            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                _sut.CompleteAppointmentAndCreatePrescriptionAsync(prescription, actingDoctorId: 1));

            _unitOfWorkMock.Verify(u => u.BeginTransaction(), Times.Once);
            _unitOfWorkMock.Verify(u => u.Rollback(), Times.Once);
            _unitOfWorkMock.Verify(u => u.Commit(), Times.Never);
        }

        private static Prescription CreateValidPrescription(int appointmentId) => new()
        {
            AppointmentId = appointmentId,
            Diagnosis = "Üst solunum yolu enfeksiyonu",
            Medications = "Parol 500mg (Günde 2 kez, tok)",
            Notes = "Bol sıvı tüketimi önerilir."
        };
    }
}
