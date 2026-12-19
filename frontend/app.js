const cfg = window.BOOKSTORE_CONFIG;
const userPool = new AmazonCognitoIdentity.CognitoUserPool({ UserPoolId: cfg.userPoolId, ClientId: cfg.clientId });
const $ = (id) => document.getElementById(id);

let session = null;     // CognitoUserSession of the signed-in user
let groups = [];        // Cognito groups from the access token
let cursor = null;      // paging cursor returned by GET /books
let editingId = null;   // book being edited, null when adding
let pendingUser = null; // user that must set a new password (admin-created accounts)
let allBooks = [];      // books loaded so far; search and genre filter work on this list
let genreFilter = "";

function showMessage(text, ok = true) {
  const box = $("message");
  box.textContent = text;
  box.className = ok ? "ok" : "error";
}

// The authorizer validates the ACCESS token (it checks the client_id claim), not the ID token.
async function api(path, options = {}) {
  const headers = { ...(options.headers || {}) };
  if (session) headers.Authorization = `Bearer ${session.getAccessToken().getJwtToken()}`;
  if (options.body) headers["Content-Type"] = "application/json";
  const res = await fetch(cfg.apiUrl + path, { ...options, headers });
  const text = await res.text();
  let data = null;
  try { data = text ? JSON.parse(text) : null; } catch { data = text; }
  if (!res.ok) {
    const reason = (data && (data.Data || data.message || data.Message)) || res.statusText;
    throw new Error(`${res.status}: ${typeof reason === "string" ? reason : JSON.stringify(reason)}`);
  }
  return data && data.Data !== undefined ? data.Data : data;
}

function setSession(s) {
  session = s;
  groups = s ? s.getAccessToken().decodePayload()["cognito:groups"] || [] : [];
  const user = userPool.getCurrentUser();
  // Username is the Cognito sub (UUID) because email is the sign-in alias; show the email instead
  const who = s ? s.getIdToken().decodePayload().email || user.getUsername() : "";
  $("user-info").textContent = s ? `${who} (${groups.join(", ") || "chưa có group"})` : "";
  $("logout").classList.toggle("hidden", !s);
  $("login-section").classList.toggle("hidden", !!s);
  $("edit-section").classList.toggle("hidden", !(groups.includes("Customer") || groups.includes("Admin")));
  $("upload-section").classList.toggle("hidden", !groups.includes("Customer"));
  resetForm();
  loadBooks(true);
}

function login(email, password, newPassword) {
  const user = pendingUser || new AmazonCognitoIdentity.CognitoUser({ Username: email, Pool: userPool });
  const callbacks = {
    onSuccess: (s) => { pendingUser = null; $("new-password-field").classList.add("hidden"); showMessage("Đăng nhập thành công"); setSession(s); },
    onFailure: (err) => showMessage(`Đăng nhập lỗi: ${err.message}`, false),
    newPasswordRequired: () => {
      pendingUser = user;
      $("new-password-field").classList.remove("hidden");
      showMessage("Tài khoản cần đặt mật khẩu mới: nhập vào ô Mật khẩu mới rồi bấm Đăng nhập", false);
    }
  };
  if (pendingUser && newPassword) {
    user.completeNewPasswordChallenge(newPassword, {}, callbacks);
  } else {
    user.authenticateUser(new AmazonCognitoIdentity.AuthenticationDetails({ Username: email, Password: password }), callbacks);
  }
}

async function loadBooks(reset) {
  if (reset) { cursor = null; allBooks = []; }
  try {
    const query = cursor ? `?pageSize=10&cursor=${encodeURIComponent(cursor)}` : "?pageSize=10";
    const result = await api(`/books${query}`);
    allBooks = allBooks.concat(result.Books);
    cursor = result.Cursor;
    $("more").classList.toggle("hidden", result.Books.length < 10);
    renderList();
  } catch (e) {
    showMessage(`Không tải được danh sách: ${e.message}`, false);
  }
}

function renderList() {
  const term = $("search").value.trim().toLowerCase();
  const shown = allBooks.filter((b) =>
    (!genreFilter || (b.Genre || "").toLowerCase() === genreFilter.toLowerCase()) &&
    (!term || `${b.Name} ${b.Author}`.toLowerCase().includes(term)));
  $("books").innerHTML = "";
  shown.forEach(renderBook);
  if (shown.length === 0) {
    const text = allBooks.length === 0 ? "Chưa có sách nào" : "Không có sách phù hợp";
    $("books").innerHTML = `<tr><td colspan="8" class="muted">${text}</td></tr>`;
  }
  $("empty-state").classList.toggle("hidden", allBooks.length > 0);
  // Book picker of the upload section
  const picker = $("upload-book");
  const selected = picker.value;
  picker.innerHTML = allBooks.length ? "" : `<option value="">(chưa có sách nào)</option>`;
  allBooks.forEach((b) => picker.add(new Option(b.Name, b.BookId)));
  if (allBooks.some((b) => b.BookId === selected)) picker.value = selected;
  $("upload-button").disabled = allBooks.length === 0;
  $("upload-empty").classList.toggle("hidden", allBooks.length > 0);
}

function renderBook(book) {
  const row = document.createElement("tr");
  [book.Name, book.Author, book.Genre, book.Condition, book.Price, book.Quantity, book.CoverImage ? "Có" : "-"]
    .forEach((value) => { const td = document.createElement("td"); td.textContent = value ?? ""; row.appendChild(td); });
  const actions = document.createElement("td");
  if (groups.includes("Customer") || groups.includes("Admin")) actions.appendChild(button("Sửa", () => startEdit(book)));
  if (groups.includes("Customer")) actions.appendChild(button("Ảnh bìa", () => startUpload(book)));
  if (groups.includes("Admin")) actions.appendChild(button("Xóa", () => deleteBook(book)));
  row.appendChild(actions);
  $("books").appendChild(row);
}

async function deleteBook(book) {
  if (!confirm(`Xóa sách "${book.Name}"? Không hoàn tác được.`)) return;
  try {
    await api(`/books/${book.BookId}`, { method: "DELETE" });
    if (editingId === book.BookId) resetForm();
    showMessage(`Đã xóa sách: ${book.Name}`);
    loadBooks(true);
  } catch (err) {
    showMessage(`Xóa lỗi: ${err.message}`, false);
  }
}

function button(label, onClick) {
  const b = document.createElement("button");
  b.textContent = label;
  b.className = "btn-small";
  b.onclick = onClick;
  return b;
}

function startEdit(book) {
  const form = $("book-form");
  editingId = book.BookId;
  for (const [field, key] of Object.entries({ name: "Name", author: "Author", publisher: "Publisher", isbn: "ISBN", genre: "Genre", bookType: "BookType", condition: "Condition", year: "Year", price: "Price", quantity: "Quantity", summary: "Summary" })) {
    form[field].value = book[key] ?? "";
  }
  $("form-title").textContent = `Sửa sách: ${book.Name}`;
  $("edit-section").scrollIntoView();
}

function resetForm() {
  editingId = null;
  $("book-form").reset();
  $("form-title").textContent = groups.includes("Customer") ? "Thêm sách" : "Sửa sách (chọn nút Sửa trong danh sách)";
}

function startUpload(book) {
  $("upload-book").value = book.BookId;
  $("upload-section").scrollIntoView({ behavior: "smooth" });
}

$("login-form").addEventListener("submit", (e) => {
  e.preventDefault();
  const f = e.target;
  login(f.email.value, f.password.value, f.newPassword.value);
});

$("logout").addEventListener("click", () => {
  userPool.getCurrentUser()?.signOut();
  setSession(null);
});

$("more").addEventListener("click", () => loadBooks(false));
$("search").addEventListener("input", renderList);
$("filters").addEventListener("click", (e) => {
  const chip = e.target.closest(".filter");
  if (!chip) return;
  document.querySelectorAll("#filters .filter").forEach((f) => f.classList.toggle("active", f === chip));
  genreFilter = chip.dataset.genre;
  renderList();
});
$("empty-add").addEventListener("click", () => {
  if (groups.includes("Customer")) {
    resetForm();
    $("edit-section").scrollIntoView({ behavior: "smooth" });
    $("book-form").name.focus();
  } else {
    $("login-section").scrollIntoView({ behavior: "smooth" });
    showMessage(session ? "Chỉ group Customer được thêm sách" : "Đăng nhập với group Customer để thêm sách", false);
  }
});
$("cancel-edit").addEventListener("click", resetForm);

$("book-form").addEventListener("submit", async (e) => {
  e.preventDefault();
  const f = e.target;
  const body = {
    name: f.name.value, author: f.author.value, publisher: f.publisher.value, isbn: f.isbn.value, genre: f.genre.value,
    bookType: f.bookType.value, condition: f.condition.value, summary: f.summary.value,
    year: f.year.value ? Number(f.year.value) : null, price: Number(f.price.value), quantity: Number(f.quantity.value)
  };
  if (!editingId && !groups.includes("Customer")) { showMessage("Chỉ group Customer được thêm sách", false); return; }
  try {
    if (editingId) {
      await api(`/books/${editingId}`, { method: "PUT", body: JSON.stringify(body) });
      showMessage("Đã cập nhật sách");
    } else {
      const id = await api("/books", { method: "POST", body: JSON.stringify(body) });
      showMessage(`Đã thêm sách (id ${id})`);
    }
    resetForm();
    loadBooks(true);
  } catch (err) {
    showMessage(`Lưu lỗi: ${err.message}`, false);
  }
});

$("upload-form").addEventListener("submit", async (e) => {
  e.preventDefault();
  const file = e.target.file.files[0];
  const ext = file.name.toLowerCase().endsWith(".png") ? "png" : "jpg";
  try {
    // 1) API returns a presigned S3 PUT URL; 2) the browser uploads straight to S3 with the same Content-Type
    const bookId = $("upload-book").value;
    if (!bookId) throw new Error("chưa có sách nào, hãy thêm sách trước");
    const url = await api(`/books/${bookId}/cover.${ext}`);
    const res = await fetch(url, { method: "PUT", headers: { "Content-Type": ext === "png" ? "image/png" : "image/jpeg" }, body: file });
    if (!res.ok) throw new Error(`S3 trả về ${res.status}`);
    showMessage("Đã tải ảnh lên. Ảnh sẽ được kiểm duyệt và resize trong khoảng 1 phút.");
    e.target.reset();
  } catch (err) {
    showMessage(`Tải ảnh lỗi: ${err.message}`, false);
  }
});

// Restore the session kept by amazon-cognito-identity-js in localStorage
const current = userPool.getCurrentUser();
if (current) {
  current.getSession((err, s) => setSession(!err && s && s.isValid() ? s : null));
} else {
  setSession(null);
}
