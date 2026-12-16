using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using FritzManager;

namespace FritzBox
{
    public enum PhoneTypeFormat
    {
        Display,
        XML
    }

    public partial class EditPhoneBook : Form
    {
        private PhoneBook phoneBook = new PhoneBook();
        private bool phoneNumberChanges;

        public EditPhoneBook()
        {
            InitializeComponent();
        }

        private void fillTable()
        {
            string uniqueID, name, ringTonePath, imageURL;
            bool showCallNotification;

            phoneBook.LoadPhoneBookFromXMLFile();

            foreach (PhoneBookItem phoneBookItem in phoneBook.Items.Values)
            {
                uniqueID = phoneBookItem.UniqueID;
                name = phoneBookItem.Name;
                showCallNotification = phoneBookItem.ShowCallNotification;
                ringTonePath = phoneBookItem.RingTonePath;
                imageURL = phoneBookItem.ImageURL;

                dataGridView.Rows.Add(uniqueID, name, showCallNotification, ringTonePath, imageURL);
            }
        }

        private int getPhoneNumberType(string phoneNumberType)
        {
            switch (phoneNumberType.ToLower())
            {
                case "home":
                    return 0;
                case "work":
                    return 1;
                case "business":
                    return 1;
                case "mobile":
                    return 2;
                default:
                    return -1;
            }
        }
        
        private string getPhoneNumberType(int phoneNumberType, PhoneTypeFormat phoneTypeFormat)
        {
            switch (phoneNumberType)
            {
                case 0:
                    if (phoneTypeFormat == PhoneTypeFormat.Display) return "Home";                        
                    else return "home";
                case 1:
                    if (phoneTypeFormat == PhoneTypeFormat.Display) return "Business";
                    else return "work";
                case 2:
                    if (phoneTypeFormat == PhoneTypeFormat.Display) return "Mobile";
                    else return "mobile";
                default:
                    return String.Empty;
            }
        }

        private void updatePhoneNumbersInContactItem()
        {
            if (dataGridView.CurrentRow.Index != dataGridView.NewRowIndex)
            {
                string contactID = dataGridView.CurrentRow.Cells[0].Value.ToString();
                PhoneBookItem contact = phoneBook.Items[contactID];

                contact.PhoneNumbers = new PhoneNumber[3];
                PhoneNumber[] phoneNumbers = { new PhoneNumber(), new PhoneNumber(), new PhoneNumber() };
                contact.PhoneNumbers = phoneNumbers;

                PhoneNumber phoneNumber;

                if (textBoxPhoneNumber1.Text != string.Empty)
                {
                    if (comboBoxPhoneNumber1.SelectedIndex != -1)
                    {
                        phoneNumber = new PhoneNumber();
                        phoneNumber.type = getPhoneNumberType(comboBoxPhoneNumber1.SelectedIndex, PhoneTypeFormat.XML);
                        phoneNumber.Value = textBoxPhoneNumber1.Text;

                        contact.PhoneNumbers[0] = phoneNumber;
                    }
                    else return;
                }

                if (textBoxPhoneNumber2.Text != string.Empty)
                {
                    if (comboBoxPhoneNumber2.SelectedIndex != -1)
                    {
                        phoneNumber = new PhoneNumber();
                        phoneNumber.type = getPhoneNumberType(comboBoxPhoneNumber2.SelectedIndex, PhoneTypeFormat.XML);
                        phoneNumber.Value = textBoxPhoneNumber2.Text;

                        contact.PhoneNumbers[1] = phoneNumber;
                    }
                    else return;
                }

                if (textBoxPhoneNumber3.Text != string.Empty)
                {
                    if (comboBoxPhoneNumber3.SelectedIndex != -1)
                    {
                        phoneNumber = new PhoneNumber();
                        phoneNumber.type = getPhoneNumberType(comboBoxPhoneNumber3.SelectedIndex, PhoneTypeFormat.XML);
                        phoneNumber.Value = textBoxPhoneNumber3.Text;

                        contact.PhoneNumbers[2] = phoneNumber;
                    }
                    else return;
                }

                // transfer changed contact to phone book
                phoneBook.EditItem(contact);

                phoneNumberChanges = false;
            }
        }

        private void updatePhoneNumbersInGUI(PhoneBookItem contact)
        {
            // load phone numbers
            int numberPosition = 0;

            // unregister change events during automatic data load
            unregisterPhoneNumberFieldChanges();

            clearPhoneNumberFields();

            if (contact.PhoneNumbers != null)
            {
                foreach (PhoneNumber phoneNumber in contact.PhoneNumbers)
                {
                    if (!String.IsNullOrEmpty(phoneNumber.Value))
                    {
                        // fill in phone types and numbers
                        switch (numberPosition)
                        {
                            case 0:
                                if (Settings.SynchronizePhoneBook)
                                {
                                    comboBoxPhoneNumber1.Items.Clear();

                                    comboBoxPhoneNumber1.Items.Add(getPhoneNumberType(getPhoneNumberType(phoneNumber.type), PhoneTypeFormat.Display));
                                    comboBoxPhoneNumber1.SelectedIndex = 0;
                                }
                                else comboBoxPhoneNumber1.SelectedIndex = getPhoneNumberType(phoneNumber.type);

                                textBoxPhoneNumber1.Text = phoneNumber.Value;
                                break;

                            case 1:
                                if (Settings.SynchronizePhoneBook)
                                {
                                    comboBoxPhoneNumber2.Items.Clear();

                                    comboBoxPhoneNumber2.Items.Add(getPhoneNumberType(getPhoneNumberType(phoneNumber.type), PhoneTypeFormat.Display));
                                    comboBoxPhoneNumber2.SelectedIndex = 0;
                                }
                                else comboBoxPhoneNumber2.SelectedIndex = getPhoneNumberType(phoneNumber.type);

                                textBoxPhoneNumber2.Text = phoneNumber.Value;
                                break;

                            case 2:
                                if (Settings.SynchronizePhoneBook)
                                {
                                    comboBoxPhoneNumber3.Items.Clear();

                                    comboBoxPhoneNumber3.Items.Add(getPhoneNumberType(getPhoneNumberType(phoneNumber.type), PhoneTypeFormat.Display));
                                    comboBoxPhoneNumber3.SelectedIndex = 0;
                                }
                                else comboBoxPhoneNumber3.SelectedIndex = getPhoneNumberType(phoneNumber.type);

                                textBoxPhoneNumber3.Text = phoneNumber.Value;
                                break;
                        }
                    }
                    else if (Settings.SynchronizePhoneBook)
                    {
                        switch (numberPosition)
                        {
                            case 0:
                                comboBoxPhoneNumber1.Items.Clear();
                                break;
                            case 1:
                                comboBoxPhoneNumber2.Items.Clear();
                                break;
                            case 2:
                                comboBoxPhoneNumber3.Items.Clear();
                                break;
                        }
                    }

                    numberPosition++;
                }
            }

            // register events after row adding
            registerPhoneNumberFieldChanges();
        }

        private void clearPhoneNumberFields()
        {
            // clear phone type and number fields
            comboBoxPhoneNumber1.SelectedIndex = -1;
            textBoxPhoneNumber1.ResetText();
            comboBoxPhoneNumber2.SelectedIndex = -1;
            textBoxPhoneNumber2.ResetText();
            comboBoxPhoneNumber3.SelectedIndex = -1;
            textBoxPhoneNumber3.ResetText();
        }

        private void registerPhoneNumberFieldChanges()
        {
            if (!Settings.SynchronizePhoneBook)
            {
                comboBoxPhoneNumber1.SelectedIndexChanged += comboBoxPhoneNumbers_SelectedIndexChanged;
                comboBoxPhoneNumber2.SelectedIndexChanged += comboBoxPhoneNumbers_SelectedIndexChanged;
                comboBoxPhoneNumber3.SelectedIndexChanged += comboBoxPhoneNumbers_SelectedIndexChanged;

                textBoxPhoneNumber1.TextChanged += textBoxPhoneNumbers_TextChanged;
                textBoxPhoneNumber2.TextChanged += textBoxPhoneNumbers_TextChanged;
                textBoxPhoneNumber3.TextChanged += textBoxPhoneNumbers_TextChanged;

                textBoxPhoneNumber1.Enter += textBoxPhoneNumber1_Enter;
                textBoxPhoneNumber2.Enter += textBoxPhoneNumber2_Enter;
                textBoxPhoneNumber3.Enter += textBoxPhoneNumber3_Enter;
            }
        }

        private void unregisterPhoneNumberFieldChanges()
        {
            if (!Settings.SynchronizePhoneBook)
            {
                comboBoxPhoneNumber1.SelectedIndexChanged -= comboBoxPhoneNumbers_SelectedIndexChanged;
                comboBoxPhoneNumber2.SelectedIndexChanged -= comboBoxPhoneNumbers_SelectedIndexChanged;
                comboBoxPhoneNumber3.SelectedIndexChanged -= comboBoxPhoneNumbers_SelectedIndexChanged;

                textBoxPhoneNumber1.TextChanged -= textBoxPhoneNumbers_TextChanged;
                textBoxPhoneNumber2.TextChanged -= textBoxPhoneNumbers_TextChanged;
                textBoxPhoneNumber3.TextChanged -= textBoxPhoneNumbers_TextChanged;

                textBoxPhoneNumber1.Enter -= textBoxPhoneNumber1_Enter;
                textBoxPhoneNumber2.Enter -= textBoxPhoneNumber2_Enter;
                textBoxPhoneNumber3.Enter -= textBoxPhoneNumber3_Enter;
            }
        }

        private void updateContactCount()
        {
            if (phoneBook.Count > 1) label1.Text = phoneBook.Count + " contacts";
            else if (phoneBook.Count == 1) label1.Text = phoneBook.Count + " contacts";
            else if (phoneBook.Count == 0) label1.Text = "No contacts";
        }

        private void EditPhoneBook_Load(object sender, EventArgs e)
        {
            dataGridView.Columns[4].Visible = Settings.ManualContactImagePathEntry || !Settings.SynchronizePhoneBook;

            dataGridView.Columns[1].ReadOnly = Settings.SynchronizePhoneBook;

            dataGridView.AllowUserToAddRows = !Settings.SynchronizePhoneBook;
            dataGridView.AllowUserToDeleteRows = !Settings.SynchronizePhoneBook;

            buttonDeleteSelectedContact.Visible = !Settings.SynchronizePhoneBook;

            textBoxPhoneNumber1.ReadOnly = Settings.SynchronizePhoneBook;
            textBoxPhoneNumber2.ReadOnly = Settings.SynchronizePhoneBook;
            textBoxPhoneNumber3.ReadOnly = Settings.SynchronizePhoneBook;

            // monitor changes
            dataGridView.SelectionChanged += new EventHandler(dataGridView_SelectionChanged);
            dataGridView.CellValueChanged += new DataGridViewCellEventHandler(dataGridView_CellValueChanged);

            if (!Settings.SynchronizePhoneBook)
            {
                dataGridView.RowValidating += dataGridView_RowValidating;
                dataGridView.UserAddedRow += dataGridView_UserAddedRow;
            }

            registerPhoneNumberFieldChanges();
            
            fillTable();

            if (dataGridView.Rows.Count == 0 && Settings.SynchronizePhoneBook)
            {
                MessageBox.Show("No phone book entries yet!" + Environment.NewLine + "Add a phone book in the FRITZ!Box settings and start MediaPortal to synchronize contacts!", "Edit phone book", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
                this.Close();
            }
        }

        private void dataGridView_SelectionChanged(object sender, EventArgs e)
        {
            if (dataGridView.SelectedCells[0].RowIndex != dataGridView.NewRowIndex)
            {
                // get picture path for selected contact
                string contactID = dataGridView.CurrentRow.Cells[0].Value.ToString();
                PhoneBookItem contact = phoneBook.Items[contactID];
                string contactPicturePath = phoneBook.GetContactImagePath(contact);

                // show picture
                pictureBoxCaller.ImageLocation = contactPicturePath;

                updatePhoneNumbersInGUI(contact);
            }
            else clearPhoneNumberFields();
        }

        private void dataGridView_CellValueChanged(object sender, DataGridViewCellEventArgs e)
        {
            if (e.ColumnIndex != 0) // not contact ID field
            {
                string contactID = dataGridView.Rows[e.RowIndex].Cells[0].Value.ToString();
                PhoneBookItem contact = phoneBook.Items[contactID];
                object newValue = dataGridView.Rows[e.RowIndex].Cells[e.ColumnIndex].Value;

                // update contact
                switch (e.ColumnIndex)
                {
                    case 1:
                        contact.Name = (string)newValue;
                        phoneBook.SortPhoneBook();
                        break;

                    case 2:
                        contact.ShowCallNotification = (bool)newValue;
                        break;

                    case 3:
                        contact.RingTonePath = (string)newValue;
                        break;

                    case 4:
                        contact.ImageURL = (string)newValue;
                        break;
                }

                // transfer changed contact to phone book
                phoneBook.EditItem(contact);
            }
        }

        private void EditPhoneBook_FormClosing(object sender, FormClosingEventArgs e)
        {
            // confirm unsaved changes
            dataGridView.EndEdit(); // open table changes
            if (phoneNumberChanges) updatePhoneNumbersInContactItem();

            phoneBook.SavePhoneBookToXMLFile();

            // unregister event monitors
            dataGridView.SelectionChanged -= new EventHandler(dataGridView_SelectionChanged);
            dataGridView.CellValueChanged -= new DataGridViewCellEventHandler(dataGridView_CellValueChanged);

            if (!Settings.SynchronizePhoneBook)
            {
                dataGridView.RowValidating -= dataGridView_RowValidating;
                dataGridView.UserAddedRow -= dataGridView_UserAddedRow;
            }

            unregisterPhoneNumberFieldChanges();
        }

        private void comboBoxPhoneNumbers_SelectedIndexChanged(object sender, EventArgs e)
        {
            phoneNumberChanges = true;
        }

        private void textBoxPhoneNumbers_TextChanged(object sender, EventArgs e)
        {
            phoneNumberChanges = true;
        }

        private void textBoxPhoneNumber1_Enter(object sender, EventArgs e)
        {
            if (comboBoxPhoneNumber1.SelectedIndex == -1)
            {
                MessageBox.Show("Please select a phone number type for the first number field!", "Missing phone number type", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
                comboBoxPhoneNumber1.Focus();
            }
        }

        private void textBoxPhoneNumber2_Enter(object sender, EventArgs e)
        {
            if (comboBoxPhoneNumber2.SelectedIndex == -1)
            {
                MessageBox.Show("Please select a phone number type for the second number field!", "Missing phone number type", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
                comboBoxPhoneNumber2.Focus();
            }
        }

        private void textBoxPhoneNumber3_Enter(object sender, EventArgs e)
        {
            if (comboBoxPhoneNumber3.SelectedIndex == -1)
            {
                MessageBox.Show("Please select a phone number type for the third number field!", "Missing phone number type", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
                comboBoxPhoneNumber3.Focus();
            }
        }

        private void dataGridView_UserAddedRow(object sender, DataGridViewRowEventArgs e)
        {
            string contactID = DateTime.Now.ToBinary().ToString();

            dataGridView.CurrentRow.Cells[0].Value = contactID;

            PhoneBookItem contact = new PhoneBookItem();
            contact.UniqueID = contactID;

            phoneBook.AddItem(contact);
        }

        private void buttonDeleteContact_Click(object sender, EventArgs e)
        {
            if (dataGridView.SelectedCells.Count > 0 && dataGridView.CurrentRow.Index != dataGridView.NewRowIndex)
            {
                string contactID = dataGridView.Rows[dataGridView.SelectedCells[0].RowIndex].Cells[0].Value.ToString();
                phoneBook.DeleteItem(contactID);

                dataGridView.Rows.RemoveAt(dataGridView.SelectedCells[0].RowIndex);
            }
        }

        private void dataGridView_RowValidating(object sender, DataGridViewCellCancelEventArgs e)
        {
            if (phoneNumberChanges) updatePhoneNumbersInContactItem();
        }

        private void dataGridView_RowsAdded(object sender, DataGridViewRowsAddedEventArgs e)
        {
            updateContactCount();
        }

        private void dataGridView_RowsRemoved(object sender, DataGridViewRowsRemovedEventArgs e)
        {
            updateContactCount();
        }
    }
}
