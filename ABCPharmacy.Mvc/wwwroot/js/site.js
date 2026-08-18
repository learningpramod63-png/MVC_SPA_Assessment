const appShell = document.querySelector(".app-shell");

if (appShell) {
    const apiBaseUrl = appShell.dataset.apiBaseUrl;
    const medicineRows = document.querySelector("#medicineRows");
    const saleRows = document.querySelector("#saleRows");
    const saleMedicine = document.querySelector("#saleMedicine");
    const searchInput = document.querySelector("#searchInput");
    const medicineForm = document.querySelector("#medicineForm");
    const saleForm = document.querySelector("#saleForm");
    const refreshButton = document.querySelector("#refreshButton");
    const alertBox = document.querySelector("#alert");

    let medicines = [];

    const showAlert = (message, type = "success") => {
        alertBox.textContent = message;
        alertBox.className = `alert alert-${type}`;
        window.setTimeout(() => alertBox.classList.add("d-none"), 3500);
    };

    const requestJson = async (url, options = {}) => {
        const response = await fetch(url, {
            headers: { "Content-Type": "application/json" },
            ...options
        });

        if (!response.ok) {
            const error = await response.json().catch(() => ({ message: "Request failed." }));
            throw new Error(error.message || "Request failed.");
        }

        return response.json();
    };

    const formatCurrency = (value) =>
        new Intl.NumberFormat("en-IN", { style: "currency", currency: "INR" }).format(value);

    const formatDate = (value) =>
        new Intl.DateTimeFormat("en-IN", { dateStyle: "medium" }).format(new Date(`${value}T00:00:00`));

    const getRowClass = (medicine) => {
        const today = new Date();
        today.setHours(0, 0, 0, 0);
        const expiry = new Date(`${medicine.expiryDate}T00:00:00`);
        const daysToExpiry = Math.ceil((expiry - today) / (1000 * 60 * 60 * 24));

        if (daysToExpiry < 30) {
            return "expiry-warning";
        }

        if (medicine.quantity < 10) {
            return "stock-warning";
        }

        return "";
    };

    const renderMedicines = () => {
        if (medicines.length === 0) {
            medicineRows.innerHTML = `<tr><td colspan="5">No medicines found.</td></tr>`;
            saleMedicine.innerHTML = `<option value="">No medicines available</option>`;
            return;
        }

        medicineRows.innerHTML = medicines.map(medicine => `
            <tr class="${getRowClass(medicine)}">
                <td>${medicine.fullName}</td>
                <td>${formatDate(medicine.expiryDate)}</td>
                <td>${medicine.quantity}</td>
                <td>${formatCurrency(medicine.price)}</td>
                <td>${medicine.brand}</td>
            </tr>
        `).join("");

        saleMedicine.innerHTML = medicines.map(medicine => `
            <option value="${medicine.id}">${medicine.fullName} (${medicine.quantity} in stock)</option>
        `).join("");
    };

    const renderSales = (sales) => {
        if (sales.length === 0) {
            saleRows.innerHTML = `<li>No sales recorded yet.</li>`;
            return;
        }

        saleRows.innerHTML = sales.slice(0, 5).map(sale => `
            <li>
                <strong>${sale.medicineName}</strong>
                <span>${sale.quantity} sold for ${formatCurrency(sale.totalPrice)}</span>
            </li>
        `).join("");
    };

    const loadMedicines = async () => {
        const query = searchInput.value.trim();
        const url = new URL(`${apiBaseUrl}/api/medicines`);
        if (query) {
            url.searchParams.set("search", query);
        }

        medicines = await requestJson(url);
        renderMedicines();
    };

    const loadSales = async () => {
        const sales = await requestJson(`${apiBaseUrl}/api/sales`);
        renderSales(sales);
    };

    medicineForm.addEventListener("submit", async (event) => {
        event.preventDefault();
        const formData = new FormData(medicineForm);
        const payload = Object.fromEntries(formData.entries());
        payload.quantity = Number(payload.quantity);
        payload.price = Number(payload.price);

        try {
            await requestJson(`${apiBaseUrl}/api/medicines`, {
                method: "POST",
                body: JSON.stringify(payload)
            });
            medicineForm.reset();
            await loadMedicines();
            showAlert("Medicine added successfully.");
        } catch (error) {
            showAlert(error.message, "danger");
        }
    });

    saleForm.addEventListener("submit", async (event) => {
        event.preventDefault();
        const formData = new FormData(saleForm);
        const payload = {
            medicineId: Number(formData.get("medicineId")),
            quantity: Number(formData.get("quantity"))
        };

        try {
            await requestJson(`${apiBaseUrl}/api/sales`, {
                method: "POST",
                body: JSON.stringify(payload)
            });
            saleForm.reset();
            await Promise.all([loadMedicines(), loadSales()]);
            showAlert("Sale recorded successfully.");
        } catch (error) {
            showAlert(error.message, "danger");
        }
    });

    searchInput.addEventListener("input", () => {
        window.clearTimeout(searchInput.searchTimer);
        searchInput.searchTimer = window.setTimeout(loadMedicines, 250);
    });

    refreshButton.addEventListener("click", async () => {
        await Promise.all([loadMedicines(), loadSales()]);
        showAlert("Latest data loaded.");
    });

    Promise.all([loadMedicines(), loadSales()]).catch(error => showAlert(error.message, "danger"));
}
