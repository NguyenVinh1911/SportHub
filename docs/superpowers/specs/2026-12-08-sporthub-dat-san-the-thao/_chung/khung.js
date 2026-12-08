(function () {
  var ben = document.querySelector('[data-khung-ben]');
  var noiDung = document.querySelector('[data-khung-noi-dung]');
  var taiLieu = window.TAI_LIEU;

  if (!ben || !taiLieu) {
    return;
  }

  var tepHienTai = (window.location.pathname.split('/').pop() || 'index.html').toLowerCase();

  var tieuDe = document.createElement('div');
  tieuDe.className = 'ben__tieu-de';
  tieuDe.textContent = taiLieu.ten || 'Tài liệu Spec';
  ben.appendChild(tieuDe);

  if (taiLieu.phu) {
    var phu = document.createElement('p');
    phu.className = 'ben__phu';
    phu.textContent = taiLieu.phu;
    ben.appendChild(phu);
  }

  var nutMob = document.createElement('button');
  nutMob.type = 'button';
  nutMob.className = 'ben__nut-mob';
  nutMob.textContent = '☰ Mục lục tài liệu';
  nutMob.setAttribute('aria-expanded', 'false');
  ben.appendChild(nutMob);

  var boc = document.createElement('div');
  boc.className = 'ben__menu-boc an-mob';

  nutMob.addEventListener('click', function () {
    var dangAn = boc.classList.toggle('an-mob');
    nutMob.setAttribute('aria-expanded', dangAn ? 'false' : 'true');
  });

  var dsHienTai = null;
  function layDanhSach() {
    if (!dsHienTai) {
      dsHienTai = document.createElement('ul');
      dsHienTai.className = 'ben__ds';
      boc.appendChild(dsHienTai);
    }
    return dsHienTai;
  }

  (taiLieu.trang || []).forEach(function (item) {
    if (item.nhom) {
      var nhom = document.createElement('div');
      nhom.className = 'ben__nhom';
      nhom.textContent = item.nhom;
      boc.appendChild(nhom);
      dsHienTai = null;
      return;
    }

    if (item.tep) {
      var li = document.createElement('li');
      li.className = 'ben__muc';
      var a = document.createElement('a');
      a.href = item.tep;
      a.textContent = item.ten || item.tep;
      if (item.tep.toLowerCase() === tepHienTai) {
        a.className = 'dang-xem';
        a.setAttribute('aria-current', 'page');
      }
      li.appendChild(a);
      layDanhSach().appendChild(li);
    }
  });

  if (noiDung) {
    var mucTrongTrang = noiDung.querySelectorAll('h2[id], [data-muc][id]');
    if (mucTrongTrang.length > 0) {
      var khuvuc = document.createElement('div');
      khuvuc.className = 'ben__trong-trang';

      var nhan = document.createElement('div');
      nhan.className = 'ben__nhom';
      nhan.textContent = 'Trong trang này';
      khuvuc.appendChild(nhan);

      var ul = document.createElement('ul');
      ul.className = 'ben__ds';

      mucTrongTrang.forEach(function (el) {
        var li = document.createElement('li');
        li.className = 'ben__muc';
        var link = document.createElement('a');
        link.href = '#' + el.id;
        var nhanMuc = el.getAttribute('data-muc');
        link.textContent = nhanMuc && nhanMuc.trim() ? nhanMuc : el.textContent.trim();
        li.appendChild(link);
        ul.appendChild(li);
      });

      khuvuc.appendChild(ul);
      boc.appendChild(khuvuc);
    }
  }

  ben.appendChild(boc);
})();
