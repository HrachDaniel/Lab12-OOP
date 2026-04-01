using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.IO; // Бібліотека для роботи з файлами та папками (Directory, Path)
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
// Підключаємо бібліотеку COM Interop для керування програмою Word.
// Даємо їй псевдонім "Word", щоб не писати довгу назву щоразу.
using Word = Microsoft.Office.Interop.Word;

namespace Lab12_OOP
{
    public partial class Form1 : Form
    {
        // =========================================================================
        // ГЛОБАЛЬНІ ЗМІННІ (доступні в усіх методах цієї форми)
        // =========================================================================

        // wordApp - це об'єкт, який представляє саму програму Microsoft Word (процес WINWORD.EXE)
        Word.Application wordApp;

        // doc - це об'єкт, який представляє конкретний відкритий документ всередині Word
        Word.Document doc;

        // Змінна для збереження шляху до папки Templates.
        // Application.StartupPath - це папка, звідки запущена програма (зазвичай bin\Debug).
        // Path.Combine безпечно зліплює шлях до папки і слово "Templates".
        string templatesFolder = Path.Combine(Application.StartupPath, "Templates");

        public Form1()
        {
            InitializeComponent();
        }

        // =========================================================================
        // 1. ЗАВАНТАЖЕННЯ ФОРМИ: Спрацьовує автоматично при запуску програми
        // =========================================================================
        private void Form1_Load(object sender, EventArgs e)
        {
            try
            {
                // Перевіряємо, чи існує папка Templates на комп'ютері
                if (!Directory.Exists(templatesFolder))
                {
                    // Якщо папки немає, створюємо її
                    Directory.CreateDirectory(templatesFolder);
                    MessageBox.Show("Створено папку 'Templates' у директорії програми.\nПокладіть туди файли шаблонів (.docx) і перезапустіть програму.", "Увага", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return; // Зупиняємо виконання методу, бо шаблонів ще немає
                }

                // Шукаємо всі файли у папці Templates, які мають розширення, що починається на ".do" (.docx, .dotx)
                string[] files = Directory.GetFiles(templatesFolder, "*.do*");

                // Проходимося по кожному знайденому файлу
                foreach (string file in files)
                {
                    // Path.GetFileName(file) бере з повного шляху (наприклад, C:\...\Flyer.docx) тільки ім'я файлу (Flyer.docx)
                    // і додає його у випадаючий список на формі
                    cmbTemplates.Items.Add(Path.GetFileName(file));
                }

                // Якщо список не порожній, автоматично вибираємо найперший пункт (індекс 0)
                if (cmbTemplates.Items.Count > 0)
                {
                    cmbTemplates.SelectedIndex = 0;
                }
            }
            catch (Exception ex)
            {
                // Відловлюємо будь-які помилки (наприклад, немає прав доступу до папки)
                MessageBox.Show("Помилка завантаження шаблонів: " + ex.Message, "Помилка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // =========================================================================
        // 2. ПЕРЕГЛЯД ШАБЛОНУ: Відкриття обраного файлу тільки для читання
        // =========================================================================
        private void btnPreview_Click(object sender, EventArgs e)
        {
            // Перевірка: якщо користувач нічого не вибрав у списку, виходимо
            if (cmbTemplates.SelectedItem == null)
            {
                MessageBox.Show("Оберіть шаблон зі списку!", "Увага");
                return;
            }

            try
            {
                // Формуємо повний шлях до обраного шаблону
                string selectedTemplatePath = Path.Combine(templatesFolder, cmbTemplates.SelectedItem.ToString());

                // Якщо програма Word ще не запущена у фоні нашою програмою, запускаємо її
                if (wordApp == null) wordApp = new Word.Application();

                // Для методів Word (через COM-інтерфейс) багато параметрів є обов'язковими.
                // Missing.Value використовується як "порожнє місце" для тих параметрів, які нам не потрібні.
                Object missing = System.Reflection.Missing.Value;
                Object templatePathObj = selectedTemplatePath; // Передаємо шлях як об'єкт
                Object readOnly = true; // Важливий параметр: відкриваємо файл лише для читання, щоб не зіпсувати оригінал

                // Відкриваємо існуючий документ Word із заданими параметрами (всі параметри передаються за посиланням - ref)
                wordApp.Documents.Open(ref templatePathObj, ref missing, ref readOnly, ref missing,
                                       ref missing, ref missing, ref missing, ref missing,
                                       ref missing, ref missing, ref missing, ref missing,
                                       ref missing, ref missing, ref missing, ref missing);

                // Робимо вікно Word видимим для користувача
                wordApp.Visible = true;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Помилка при відкритті: " + ex.Message, "Помилка");
            }
        }

        // =========================================================================
        // 3. ДОПОМІЖНИЙ МЕТОД: Пошук і заміна тексту у Word
        // =========================================================================
        private void ReplaceInWord(string findText, string replaceText)
        {
            // Якщо документ не створений, метод не працюватиме
            if (doc == null) return;

            Object missing = System.Reflection.Missing.Value;
            Object findObj = findText;       // Що шукаємо (наприклад, "{НазваКомпанії}")
            Object replaceObj = replaceText; // На що замінюємо (дані з TextBox)

            // Вказуємо Word, що потрібно замінити ВСІ знайдені збіги в документі
            Object replaceAll = Word.WdReplace.wdReplaceAll;

            // Звертаємося до всього вмісту документа (doc.Content) і викликаємо метод пошуку (Find.Execute)
            doc.Content.Find.Execute(ref findObj, ref missing, ref missing, ref missing,
                                     ref missing, ref missing, ref missing, ref missing,
                                     ref missing, ref replaceObj, ref replaceAll,
                                     ref missing, ref missing, ref missing, ref missing);
        }

        // =========================================================================
        // 4. ГЕНЕРАЦІЯ ЛИСТІВКИ: Створення нового документа на основі шаблону
        // =========================================================================
        private void btnGenerate_Click(object sender, EventArgs e)
        {
            if (cmbTemplates.SelectedItem == null)
            {
                MessageBox.Show("Будь ласка, оберіть шаблон зі списку!", "Увага");
                return;
            }

            try
            {
                string selectedTemplateName = cmbTemplates.SelectedItem.ToString();
                string selectedTemplatePath = Path.Combine(templatesFolder, selectedTemplateName);

                if (wordApp == null) wordApp = new Word.Application();

                Object missing = System.Reflection.Missing.Value;
                Object templatePathObj = selectedTemplatePath;

                // На відміну від Open(), метод Add() створює НОВИЙ порожній документ (Документ1),
                // використовуючи наш файл як шаблон-основу.
                doc = wordApp.Documents.Add(ref templatePathObj, ref missing, ref missing, ref missing);

                // Робимо цей документ активним для редагування
                doc.Activate();

                // --- ЛОГІКА ДЛЯ ШАБЛОНУ 1: З ВІДРИВНИМИ КОРІНЦЯМИ ---
                // Якщо в назві файлу є слово "TearOff" або "1"
                if (selectedTemplateName.Contains("TearOff") || selectedTemplateName.Contains("1"))
                {
                    // Викликаємо наш універсальний метод ReplaceInWord
                    ReplaceInWord("{Заголовок}", txtEventName.Text);
                    ReplaceInWord("{ГоловнийТелефон}", txtPhone.Text);
                    ReplaceInWord("{Опис}", txtDescription.Text);

                    // Специфічна заміна для корінців знизу листівки
                    ReplaceInWord("[Товар, що продається]", txtEventName.Text);
                    ReplaceInWord("[Номер телефону]", txtPhone.Text);
                }
                // --- ЛОГІКА ДЛЯ ШАБЛОНУ 2: РОЗПРОДАЖ / ПОДІЯ ---
                else if (selectedTemplateName.Contains("Sale") || selectedTemplateName.Contains("2"))
                {
                    ReplaceInWord("{Ім'я}", "Наша Компанія");
                    ReplaceInWord("{НазваПодії}", txtEventName.Text);
                    ReplaceInWord("{Дата}", txtDate.Text);
                    ReplaceInWord("{Час}", txtTime.Text);
                    ReplaceInWord("{Місце}", txtLocation.Text);
                    ReplaceInWord("{Опис}", txtDescription.Text);
                }
                // --- УНІВЕРСАЛЬНА ЗАМІНА (якщо обрано інший невідомий шаблон) ---
                else
                {
                    ReplaceInWord("{НазваКомпанії}", txtEventName.Text);
                    ReplaceInWord("{Товар}", txtEventName.Text);
                    ReplaceInWord("{Опис}", txtDescription.Text);
                }

                // Показуємо готовий заповнений документ користувачу
                wordApp.Visible = true;
                MessageBox.Show("Документ успішно згенеровано!", "Успіх", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Помилка генерації: " + ex.Message, "Помилка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // =========================================================================
        // 5. РУЧНИЙ ПОШУК ТА ЗАМІНА (Функція за завданням)
        // =========================================================================
        private void btnReplaceText_Click(object sender, EventArgs e)
        {
            // Перевіряємо, чи є взагалі відкритий документ для редагування
            if (doc == null)
            {
                MessageBox.Show("Спочатку згенеруйте документ!", "Помилка");
                return;
            }

            // Перевіряємо, чи користувач ввів слово для пошуку
            if (string.IsNullOrWhiteSpace(txtSearch.Text))
            {
                MessageBox.Show("Введіть текст для пошуку!", "Увага");
                return;
            }

            // Викликаємо функцію заміни з даними, які користувач ввів у спеціальні поля на формі
            ReplaceInWord(txtSearch.Text, txtReplace.Text);
            MessageBox.Show("Заміну виконано!", "Інформація", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        // =========================================================================
        // 6. ЗБЕРЕЖЕННЯ ДОКУМЕНТА (Завдання)
        // =========================================================================
        private void btnSave_Click(object sender, EventArgs e)
        {
            if (doc == null)
            {
                MessageBox.Show("Немає відкритого документа для збереження.", "Помилка");
                return;
            }

            // SaveFileDialog - це стандартне вікно Windows "Зберегти як..."
            SaveFileDialog sfd = new SaveFileDialog();

            // Встановлюємо фільтр, щоб можна було зберегти тільки у форматі Word (.docx)
            sfd.Filter = "Документ Word (*.docx)|*.docx";
            sfd.Title = "Зберегти рекламну листівку";

            // Пропонуємо ім'я файлу за замовчуванням (з використанням назви події/компанії)
            sfd.FileName = "Листівка_" + txtEventName.Text + ".docx";

            // Якщо користувач натиснув "Зберегти" у діалоговому вікні (а не "Скасувати")
            if (sfd.ShowDialog() == DialogResult.OK)
            {
                Object missing = System.Reflection.Missing.Value;
                Object savePath = sfd.FileName; // Отримуємо шлях, який вибрав користувач
                Object format = Word.WdSaveFormat.wdFormatXMLDocument; // Вказуємо сучасний формат Word (.docx)

                // Метод SaveAs2 фізично записує файл на жорсткий диск комп'ютера за вказаним шляхом
                doc.SaveAs2(ref savePath, ref format, ref missing, ref missing, ref missing,
                            ref missing, ref missing, ref missing, ref missing, ref missing,
                            ref missing, ref missing, ref missing, ref missing, ref missing, ref missing);

                MessageBox.Show("Документ збережено за адресою:\n" + sfd.FileName, "Збережено", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        // =========================================================================
        // 7. ОЧИЩЕННЯ ОПЕРАТИВНОЇ ПАМ'ЯТІ: Спрацьовує при закритті форми хрестиком
        // =========================================================================
        // ВАЖЛИВО! Якщо цього не зробити, процес WINWORD.EXE назавжди залишиться 
        // висіти в оперативній пам'яті (ОЗП) комп'ютера як фоновий процес.
        private void Form1_FormClosed(object sender, FormClosedEventArgs e)
        {
            try
            {
                // Закриваємо документ
                if (doc != null)
                {
                    // Вказуємо, що примусово закриваємо файл без збереження змін (щоб не вискакували вікна підтвердження)
                    Object saveChanges = Word.WdSaveOptions.wdDoNotSaveChanges;
                    Object missing = System.Reflection.Missing.Value;
                    doc.Close(ref saveChanges, ref missing, ref missing);
                    doc = null; // Звільняємо посилання на об'єкт
                }

                // Закриваємо саму програму Word
                if (wordApp != null)
                {
                    Object missing = System.Reflection.Missing.Value;
                    wordApp.Quit(ref missing, ref missing, ref missing); // Аналог натискання хрестика у Word
                    wordApp = null;
                }
            }
            catch
            {
                // Якщо при закритті виникла помилка (наприклад, користувач вже сам закрив Word вручну),
                // ми просто ігноруємо її (порожній блок catch).
            }
        }
    }
}