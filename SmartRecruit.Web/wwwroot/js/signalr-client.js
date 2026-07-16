const jobDescriptionIdInput = document.getElementById('jobDescriptionId');
const alertBox = document.getElementById('alertBox');

function showAlert(message, type) {
    if (alertBox) {
        alertBox.innerHTML = `<div class="alert alert-${type}" role="alert">${message}</div>`;
        setTimeout(() => { alertBox.innerHTML = ''; }, 5000);
    }
}

// --- Kết nối SignalR để nhận cập nhật realtime ---
if (jobDescriptionIdInput) {
    const jobDescriptionId = parseInt(jobDescriptionIdInput.value);

    const connection = new signalR.HubConnectionBuilder()
        .withUrl("/hubs/candidate-status")
        .withAutomaticReconnect()
        .build();

    connection.on("CandidateStatusUpdated", (data) => {
        updateCandidateRow(data);
    });

    connection.start()
        .then(() => connection.invoke("JoinJobDescriptionGroup", jobDescriptionId))
        .catch(err => console.error("Lỗi kết nối SignalR:", err));

    function updateCandidateRow(data) {
        const row = document.querySelector(`tr[data-id="${data.candidateId}"]`);
        if (!row) {
            // Ứng viên mới chưa có sẵn trong bảng -> tải lại trang để hiển thị đầy đủ
            location.reload();
            return;
        }
        const statusCell = row.querySelector('.status-cell');
        const scoreCell = row.querySelector('.score-cell');
        if (statusCell) {
            if (data.status === "Completed") {
                statusCell.innerHTML = '<span class="badge bg-success">Completed</span>';
            } else if (data.status === "Processing") {
                statusCell.innerHTML = '<span class="badge bg-info text-dark">Processing</span>';
            } else if (data.status === "Failed") {
                statusCell.innerHTML = '<span class="badge bg-danger">Failed</span>';
            } else {
                statusCell.innerHTML = `<span class="badge bg-secondary">${data.status}</span>`;
            }
        }
        if (scoreCell) {
            scoreCell.textContent = data.score !== undefined && data.score !== null ? data.score : "-";
        }
    }
}

// --- Xử lý form upload bằng AJAX, không reload trang khi submit ---
const uploadForm = document.getElementById('uploadForm');
if (uploadForm) {
    uploadForm.addEventListener('submit', async (e) => {
        e.preventDefault();

        // Sử dụng FormData thu thập toàn bộ dữ liệu từ Form (Bao gồm cả FullName mới thêm lại)
        const formData = new FormData(uploadForm);
        const submitBtn = uploadForm.querySelector('button[type="submit"]');
        const originalText = submitBtn.textContent;

        submitBtn.disabled = true;
        submitBtn.textContent = 'Đang phân tích CV (có thể mất vài giây)...';

        try {
            const response = await fetch('/api/candidates/upload', {
                method: 'POST',
                body: formData
            });

            if (!response.ok) {
                let errorMsg = 'Không xác định';
                try {
                    const result = await response.json();
                    errorMsg = result.error || result.title || JSON.stringify(result);
                } catch {
                    errorMsg = await response.text();
                }
                showAlert(`Lỗi: ${errorMsg}`, 'danger');
            } else {
                showAlert('Đã tải lên ứng viên thành công!', 'success');
                uploadForm.reset(); // Xóa sạch dữ liệu vừa nhập trên Form
                setTimeout(() => location.reload(), 1000);
            }
        } catch (err) {
            showAlert(`Lỗi kết nối: ${err.message}`, 'danger');
        } finally {
            submitBtn.disabled = false;
            submitBtn.textContent = originalText;
        }
    });
}